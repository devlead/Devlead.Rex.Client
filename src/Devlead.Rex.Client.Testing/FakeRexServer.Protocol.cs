using System.Buffers;
using System.Net.WebSockets;
using Devlead.Rex.Client.Api.Data;

namespace Devlead.Rex.Client.Testing;

public sealed partial class FakeRexServer
{
    private readonly List<Task> connections = [];
    private readonly CancellationTokenSource stopping = new();

    /// <summary>Opens a connection to the control API, as the named pipe or Unix socket does.</summary>
    /// <exception cref="IOException">The server isn't <see cref="Reachable"/>.</exception>
    public Stream Connect()
    {
        if (!Reachable)
        {
            throw new IOException("The fake Rex server isn't reachable.");
        }

        var (client, server) = InMemoryDuplexStream.CreatePair();
        lock (gate)
        {
            connections.Add(ServeAsync(server, stopping.Token));
        }

        return client;
    }

    public async ValueTask DisposeAsync()
    {
        await stopping.CancelAsync();

        lock (gate)
        {
            foreach (var blockId in tunnels.Keys.ToList())
            {
                CloseTunnel(blockId, announce: false);
            }
        }

        Task[] running;
        lock (gate)
        {
            running = [.. connections];
        }

        await Task.WhenAll(running).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        stopping.Dispose();
    }

    private async Task ServeAsync(Stream stream, CancellationToken cancellationToken)
    {
        await Task.Yield();

        await using (stream)
        {
            try
            {
                switch (await UpgradeAsync(stream, cancellationToken))
                {
                    case (RexApiClient.ControlPath, _):
                        await ServeControlAsync(stream, cancellationToken);
                        break;
                    case (RexDataConnection.DataPath, var subprotocol):
                        await ServeDataAsync(stream, subprotocol, cancellationToken);
                        break;
                }
            }
            catch (Exception ex) when (ex is OperationCanceledException or WebSocketException or IOException)
            {
                // The client went away, or the server stopped.
            }
        }
    }

    private async Task ServeControlAsync(Stream stream, CancellationToken cancellationToken)
    {
        using var socket = WebSocket.CreateFromStream(stream, new WebSocketCreationOptions
        {
            IsServer = true,
            SubProtocol = RexApiClient.Subprotocol,
        });

        if (await WelcomeAsync(socket, cancellationToken) is not { } connection)
        {
            return;
        }

        // Dropping is linked to the server stopping, so it ends the connection either way.
        await Task.WhenAll(
            ReadAsync(socket, connection, connection.Dropping.Token),
            WriteAsync(socket, connection, connection.Dropping.Token));
    }

    /// <summary>Answers requests until the connection ends, then marks its client lost and ends the writing.</summary>
    private async Task ReadAsync(WebSocket socket, ControlConnection connection, CancellationToken cancellationToken)
    {
        try
        {
            while (await ReceiveAsync(socket, cancellationToken) is { } message)
            {
                using (message)
                {
                    Answer(connection, message);
                }
            }
        }
        finally
        {
            Disconnect(connection);
            connection.Outbox.Writer.TryComplete();
        }
    }

    /// <summary>Sends responses and events in the order they were queued.</summary>
    private static async Task WriteAsync(WebSocket socket, ControlConnection connection, CancellationToken cancellationToken)
    {
        await foreach (var message in connection.Outbox.Reader.ReadAllAsync(cancellationToken))
        {
            await SendAsync(socket, message, cancellationToken);
        }
    }

    /// <summary>
    /// Answers the WebSocket upgrade: the control API with its subprotocol, or a data stream with whatever subprotocol it
    /// asks for, which the HELLO's ticket then has to match.
    /// </summary>
    /// <returns>The path and subprotocol upgraded to, or null when the request got a 404.</returns>
    private static async Task<(string Path, string Subprotocol)?> UpgradeAsync(Stream stream, CancellationToken cancellationToken)
    {
        var head = await RexApiClient.ReadHeadAsync(stream, cancellationToken);
        var lines = head?.Split("\r\n") ?? [];
        var path = lines is [var requestLine, ..] && requestLine.Split(' ') is ["GET", var target, "HTTP/1.1"] ? target : null;
        var subprotocol = lines
            .Where(line => line.StartsWith("Sec-WebSocket-Protocol: ", StringComparison.OrdinalIgnoreCase))
            .Select(line => line["Sec-WebSocket-Protocol: ".Length..].Trim())
            .FirstOrDefault();

        (string, string)? upgrade = (path, subprotocol) switch
        {
            (RexApiClient.ControlPath, RexApiClient.Subprotocol) => (path, subprotocol),
            (RexDataConnection.DataPath, { Length: > 0 }) => (path, subprotocol),
            _ => null,
        };

        // The client doesn't check Sec-WebSocket-Accept, so it's left out rather than computed with SHA-1.
        var response = upgrade is not null
            ? "HTTP/1.1 101 Switching Protocols\r\n" +
              "Upgrade: websocket\r\n" +
              "Connection: Upgrade\r\n" +
              $"Sec-WebSocket-Protocol: {subprotocol}\r\n\r\n"
            : "HTTP/1.1 404 Not Found\r\nContent-Length: 0\r\n\r\n";

        await stream.WriteAsync(Encoding.ASCII.GetBytes(response), cancellationToken);
        await stream.FlushAsync(cancellationToken);
        return upgrade;
    }

    private async Task<ControlConnection?> WelcomeAsync(WebSocket socket, CancellationToken cancellationToken)
    {
        using var hello = await ReceiveAsync(socket, cancellationToken);
        if (hello?.RootElement.Deserialize(RexJsonContext.Default.Hello) is not { Type: RexFrame.Hello.TypeName } frame)
        {
            return null;
        }

        var (connection, resumed) = Hello(frame);
        int revision;
        lock (gate)
        {
            helloRevisions.Add(frame.ApiRevision);
            revision = WelcomeRevision ?? Math.Min(frame.ApiRevision, ApiRevision);
        }

        await SendAsync(
            socket,
            JsonSerializer.SerializeToUtf8Bytes(
                new RexFrame.Welcome(
                    RexFrame.Welcome.TypeName,
                    revision,
                    new(connection.Client.Id, connection.Client.ReconnectToken, resumed ? true : null)),
                RexJsonContext.Default.Welcome),
            cancellationToken);
        return connection;
    }

    private void Answer(ControlConnection connection, JsonDocument message)
    {
        if (message.RootElement.Deserialize(RexJsonContext.Default.Request) is not { Type: RexFrame.Request.TypeName } request)
        {
            return;
        }

        RexFrame.Response response;
        try
        {
            var payload = request.Payload ?? JsonSerializer.SerializeToElement(new RexEmptyResponse(), RexJsonContext.Default.RexEmptyResponse);
            response = new(RexFrame.Response.TypeName, request.Id, Invoke(request.Method, payload, connection), null);
        }
        catch (FakeRexException ex)
        {
            response = new(RexFrame.Response.TypeName, request.Id, null, new(ex.Code, ex.Status, ex.Message));
        }

        connection.Outbox.Writer.TryWrite(JsonSerializer.SerializeToUtf8Bytes(response, RexJsonContext.Default.Response));
    }

    private static async Task<JsonDocument?> ReceiveAsync(WebSocket socket, CancellationToken cancellationToken)
    {
        var received = new ArrayBufferWriter<byte>();

        while (true)
        {
            var result = await socket.ReceiveAsync(received.GetMemory(4096), cancellationToken);

            if (result.MessageType == WebSocketMessageType.Close)
            {
                await socket.CloseOutputAsync(WebSocketCloseStatus.NormalClosure, null, cancellationToken);
                return null;
            }

            received.Advance(result.Count);

            if (result.EndOfMessage)
            {
                return JsonDocument.Parse(received.WrittenMemory);
            }
        }
    }

    private static async Task SendAsync(WebSocket socket, byte[] message, CancellationToken cancellationToken)
        => await socket.SendAsync(message, WebSocketMessageType.Text, endOfMessage: true, cancellationToken);
}
