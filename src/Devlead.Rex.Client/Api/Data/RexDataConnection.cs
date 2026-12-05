using System.Net.WebSockets;

namespace Devlead.Rex.Client.Api.Data;

/// <summary>
/// One data stream to a Rex block, such as the tar of an fs block copy, over its own WebSocket at /api/data.
/// </summary>
/// <remarks>
/// The handshake is documented by Rex: the client sends HELLO (0x01 and the 16 bytes of the base64url ticket),
/// and the server answers WELCOME (32 bytes, 0x81 first) or REJECT (0x82 and a reason) as one binary message each.
/// The rex.data.bytes.v1 framing isn't documented; this follows what the rex CLI does (captured from rex cp):
/// after the handshake every binary message carries stream bytes, an empty binary message ends that side's output
/// (a half-close), and the server ends the stream with a WebSocket close: 1000 for ok, 4006 "data stream broke a rule"
/// for policy, and other 4xxx statuses for the other codes. The rex CLI also offers permessage-deflate, which is
/// optional, so this client doesn't.
/// </remarks>
public sealed class RexDataConnection : IAsyncDisposable
{
    public const string DataPath = "/api/data";
    public const string BytesSubprotocol = "rex.data.bytes.v1";

    private const byte Hello = 0x01;
    private const byte Welcome = 0x81;
    private const byte Reject = 0x82;
    private const int WelcomeLength = 32;
    private const int TicketLength = 16;

    // The server sends chunks of up to 64 KiB, so sending the same keeps messages within its limits.
    private const int ChunkLength = 64 * 1024;

    private readonly Stream stream;
    private readonly WebSocket socket;
    private bool outputEnded;
    private bool inputCompleted;

    private RexDataConnection(Stream stream, WebSocket socket)
    {
        this.stream = stream;
        this.socket = socket;
    }

    /// <summary>
    /// Opens the stream that <paramref name="ticket"/> was issued for.
    /// </summary>
    /// <exception cref="RexDataRejectedException">The server refused the ticket.</exception>
    /// <exception cref="RexProtocolException">The server can't be reached or broke the handshake.</exception>
    public static async Task<RexDataConnection> OpenAsync(
        IRexStreamConnector connector,
        RexEndpoint endpoint,
        string ticket,
        string subprotocol,
        CancellationToken cancellationToken)
    {
        var hello = new byte[1 + TicketLength];
        hello[0] = Hello;
        if (!TryDecodeTicket(ticket, hello.AsSpan(1)))
        {
            throw new RexProtocolException($"The Rex server issued a ticket that isn't {TicketLength} bytes of base64url: {ticket}");
        }

        Stream? stream = null;
        WebSocket? socket = null;
        try
        {
            stream = await connector.ConnectAsync(endpoint, cancellationToken);
            await RexApiClient.UpgradeAsync(stream, endpoint, DataPath, subprotocol, cancellationToken);
            socket = WebSocket.CreateFromStream(stream, new WebSocketCreationOptions
            {
                IsServer = false,
                SubProtocol = subprotocol,
                KeepAliveInterval = TimeSpan.FromSeconds(30),
            });

            await socket.SendAsync(hello, WebSocketMessageType.Binary, endOfMessage: true, cancellationToken);

            var answer = new byte[WelcomeLength];
            var length = await ReceiveMessageAsync(socket, answer, cancellationToken);
            return answer.AsSpan(0, length) switch
            {
                [Welcome, ..] when length == WelcomeLength => new RexDataConnection(stream, socket),
                [Reject, var reason, ..] => throw new RexDataRejectedException(reason),
                _ => throw new RexProtocolException($"Expected a WELCOME or REJECT from the Rex server, got {length} bytes."),
            };
        }
        catch (Exception ex) when (ex is not (RexProtocolException or RexDataRejectedException) && !cancellationToken.IsCancellationRequested)
        {
            socket?.Dispose();
            await DisposeQuietlyAsync(stream);
            throw new RexProtocolException($"Failed to open a data stream to {endpoint}: {ex.Message}", ex);
        }
        catch
        {
            socket?.Dispose();
            await DisposeQuietlyAsync(stream);
            throw;
        }
    }

    /// <summary>Sends stream bytes. The server reads them as one stream, whatever the message boundaries.</summary>
    public async ValueTask WriteAsync(ReadOnlyMemory<byte> data, CancellationToken cancellationToken)
    {
        ObjectDisposedException.ThrowIf(inputCompleted, this);

        // An empty message would end the input, so empty writes send nothing.
        while (!data.IsEmpty)
        {
            var chunk = data[..Math.Min(ChunkLength, data.Length)];
            await socket.SendAsync(chunk, WebSocketMessageType.Binary, endOfMessage: true, cancellationToken);
            data = data[chunk.Length..];
        }
    }

    /// <summary>Ends this side's output with an empty message, as a half-close. Later calls do nothing.</summary>
    public async ValueTask CompleteInputAsync(CancellationToken cancellationToken)
    {
        if (inputCompleted || socket.State != WebSocketState.Open)
        {
            return;
        }

        inputCompleted = true;
        await socket.SendAsync(ReadOnlyMemory<byte>.Empty, WebSocketMessageType.Binary, endOfMessage: true, cancellationToken);
    }

    /// <summary>Reads stream bytes the server sent.</summary>
    /// <returns>How many bytes were read, or 0 once the server has ended its output or the stream.</returns>
    public async ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken)
    {
        while (!outputEnded && !buffer.IsEmpty)
        {
            var result = await socket.ReceiveAsync(buffer, cancellationToken);
            switch (result)
            {
                case { MessageType: WebSocketMessageType.Close }:
                    outputEnded = true;
                    return 0;

                // An empty message is the server's half-close. Parts of a message never come back empty otherwise.
                case { Count: 0, EndOfMessage: true }:
                    outputEnded = true;
                    return 0;

                case { Count: > 0 }:
                    return result.Count;
            }
        }

        return 0;
    }

    /// <summary>
    /// Waits for the server to end the stream, dropping any bytes it still sends, and returns how it ended.
    /// </summary>
    public async Task<RexStreamEnd> WaitForEndAsync(CancellationToken cancellationToken)
    {
        var discard = new byte[4096];
        try
        {
            while (socket.State is WebSocketState.Open or WebSocketState.CloseSent)
            {
                var result = await socket.ReceiveAsync(discard, cancellationToken);
                if (result.MessageType == WebSocketMessageType.Close)
                {
                    break;
                }
            }
        }
        catch (Exception ex) when (ex is WebSocketException or IOException)
        {
            return new RexStreamEnd.Lost(ex.Message);
        }

        var end = RexStreamEnd.FromClose(socket.CloseStatus, socket.CloseStatusDescription);

        // Answer the close with the same status, as the rex CLI does.
        if (socket.State == WebSocketState.CloseReceived)
        {
            try
            {
                await socket.CloseOutputAsync(
                    socket.CloseStatus ?? WebSocketCloseStatus.NormalClosure, socket.CloseStatusDescription, cancellationToken);
            }
            catch (Exception ex) when (ex is WebSocketException or IOException)
            {
            }
        }

        return end;
    }

    /// <summary>
    /// How the server closed the stream, once a read has returned 0 because of its close; null while it hasn't closed.
    /// </summary>
    public RexStreamEnd? CloseEnd
        => socket.State is WebSocketState.CloseReceived or WebSocketState.Closed && socket.CloseStatus is not null
            ? RexStreamEnd.FromClose(socket.CloseStatus, socket.CloseStatusDescription)
            : null;

    /// <summary>
    /// Ends the stream with ok: sends a close with 1000 and waits for the server's, or answers the server's close with the
    /// same status. For a tunnel, the side that half-closed last closes the stream this way.
    /// </summary>
    public async Task CloseAsync(CancellationToken cancellationToken)
    {
        try
        {
            if (socket.State == WebSocketState.Open)
            {
                await socket.CloseAsync(WebSocketCloseStatus.NormalClosure, null, cancellationToken);
            }
            else if (socket.State == WebSocketState.CloseReceived)
            {
                await socket.CloseOutputAsync(
                    socket.CloseStatus ?? WebSocketCloseStatus.NormalClosure, socket.CloseStatusDescription, cancellationToken);
            }
        }
        catch (Exception ex) when (ex is WebSocketException or IOException)
        {
        }
    }

    public async ValueTask DisposeAsync()
    {
        // A close with 1000 from this side would end the stream; aborting leaves an unfinished copy unfinished.
        socket.Abort();
        socket.Dispose();
        await stream.DisposeAsync();
    }

    /// <summary>Reads one whole message into <paramref name="buffer"/>, dropping what doesn't fit.</summary>
    private static async Task<int> ReceiveMessageAsync(WebSocket socket, byte[] buffer, CancellationToken cancellationToken)
    {
        var length = 0;
        var overflow = new byte[256];
        while (true)
        {
            var target = length < buffer.Length ? buffer.AsMemory(length) : overflow;
            var result = await socket.ReceiveAsync(target, cancellationToken);
            if (result.MessageType == WebSocketMessageType.Close)
            {
                throw new RexProtocolException(
                    $"The Rex server closed the data connection during the handshake: {socket.CloseStatus} {socket.CloseStatusDescription}");
            }

            if (length < buffer.Length)
            {
                length += result.Count;
            }

            if (result.EndOfMessage)
            {
                return length;
            }
        }
    }

    private static bool TryDecodeTicket(string ticket, Span<byte> destination)
        => System.Buffers.Text.Base64Url.IsValid(ticket, out var length) && length == TicketLength
            && System.Buffers.Text.Base64Url.DecodeFromChars(ticket, destination) == TicketLength;

    private static async ValueTask DisposeQuietlyAsync(Stream? stream)
    {
        if (stream is not null)
        {
            await stream.DisposeAsync();
        }
    }
}
