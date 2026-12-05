using System.Net.WebSockets;
using Devlead.Rex.Client.Api.Data;

namespace Devlead.Rex.Client.Testing;

public sealed partial class FakeRexServer
{
    private const long TicketLifetimeMs = 30_000;
    private const int ChunkLength = 64 * 1024;
    private const string PolicyReason = "data stream broke a rule";

    private readonly List<FakeRexTransfer> transfers = [];
    private byte? rejectReason;
    private (int Status, string Reason)? streamFailure;

    /// <summary>The data streams served, in the order they ended.</summary>
    public IReadOnlyList<FakeRexTransfer> Transfers
    {
        get
        {
            lock (gate)
            {
                return [.. transfers];
            }
        }
    }

    /// <summary>Makes every later data stream's HELLO answer with a REJECT for <paramref name="reason"/>.</summary>
    public void RejectStreams(byte reason)
    {
        lock (gate)
        {
            rejectReason = reason;
        }
    }

    /// <summary>
    /// Makes every later data stream end with <paramref name="status"/>: an upload once its tar is in, a download before
    /// it sends anything.
    /// </summary>
    public void FailStreams(int status, string reason)
    {
        lock (gate)
        {
            streamFailure = (status, reason);
        }
    }

    private async Task ServeDataAsync(Stream stream, string subprotocol, CancellationToken cancellationToken)
    {
        using var socket = WebSocket.CreateFromStream(stream, new WebSocketCreationOptions { IsServer = true, SubProtocol = subprotocol });

        var hello = await ReceiveBinaryAsync(socket, cancellationToken);
        Transfer? transfer = null;
        byte? reason;
        lock (gate)
        {
            reason = hello is not { Length: 17 } || hello[0] != 0x01 ? (byte)0x05
                : rejectReason is { } rejected ? rejected
                : !tickets.Remove(System.Buffers.Text.Base64Url.EncodeToString(hello.AsSpan(1)), out transfer) ? (byte)0x01
                : subprotocol != RexDataConnection.BytesSubprotocol ? (byte)0x07
                : null;
        }

        if (reason is { } refused)
        {
            await socket.SendAsync(new byte[] { 0x82, refused }, WebSocketMessageType.Binary, endOfMessage: true, cancellationToken);
            return;
        }

        var welcome = new byte[32];
        welcome[0] = 0x81;
        await socket.SendAsync(welcome, WebSocketMessageType.Binary, endOfMessage: true, cancellationToken);

        switch (transfer)
        {
            case Transfer.Upload upload:
                await ReceiveUploadAsync(socket, upload, cancellationToken);
                break;
            case Transfer.Download download:
                await SendDownloadAsync(socket, download, cancellationToken);
                break;
            case Transfer.TunnelDial dial:
                await ServeDialAsync(socket, dial, cancellationToken);
                break;
            case Transfer.TunnelAccepted accepted:
                await ServeAcceptedAsync(socket, accepted, cancellationToken);
                break;
        }
    }

    private async Task ReceiveUploadAsync(WebSocket socket, Transfer.Upload upload, CancellationToken cancellationToken)
    {
        // The block sends nothing, so it ends its output at once, as the real one does.
        await socket.SendAsync(ReadOnlyMemory<byte>.Empty, WebSocketMessageType.Binary, endOfMessage: true, cancellationToken);

        using var tar = new MemoryStream();
        if (!await ReceiveUntilEndAsync(socket, tar, cancellationToken))
        {
            return;
        }

        (int Status, string Reason)? failure;
        lock (gate)
        {
            failure = streamFailure;
        }

        var problem = failure is null ? FileSystem.ReadTar(tar.ToArray(), upload.Path, upload.Roots, upload.Entries) : null;
        await EndAsync(
            socket,
            new FakeRexTransfer(
                "upload",
                upload.Path,
                failure?.Status ?? (problem is null ? (int)WebSocketCloseStatus.NormalClosure : RexStreamEnd.PolicyStatus),
                failure?.Reason ?? problem),
            failure?.Reason ?? (problem is null ? null : PolicyReason),
            cancellationToken);
    }

    private async Task SendDownloadAsync(WebSocket socket, Transfer.Download download, CancellationToken cancellationToken)
    {
        (int Status, string Reason)? failure;
        lock (gate)
        {
            failure = streamFailure;
        }

        if (failure is { } failed)
        {
            await EndAsync(socket, new FakeRexTransfer("download", download.Paths, failed.Status, failed.Reason), failed.Reason, cancellationToken);
            return;
        }

        for (var offset = 0; offset < download.Tar.Length; offset += ChunkLength)
        {
            var chunk = download.Tar.AsMemory(offset, Math.Min(ChunkLength, download.Tar.Length - offset));
            await socket.SendAsync(chunk, WebSocketMessageType.Binary, endOfMessage: true, cancellationToken);
        }

        await socket.SendAsync(ReadOnlyMemory<byte>.Empty, WebSocketMessageType.Binary, endOfMessage: true, cancellationToken);

        // The client ends its output too, with nothing before it.
        if (await ReceiveUntilEndAsync(socket, Stream.Null, cancellationToken))
        {
            await EndAsync(
                socket, new FakeRexTransfer("download", download.Paths, (int)WebSocketCloseStatus.NormalClosure), null, cancellationToken);
        }
    }

    private async Task EndAsync(WebSocket socket, FakeRexTransfer end, string? reason, CancellationToken cancellationToken)
    {
        lock (gate)
        {
            transfers.Add(end);
        }

        await socket.CloseAsync((WebSocketCloseStatus)end.Status, reason, cancellationToken);
    }

    /// <summary>Copies stream bytes to <paramref name="destination"/> until the client's empty message.</summary>
    /// <returns>False when the client closed or left instead.</returns>
    private static async Task<bool> ReceiveUntilEndAsync(WebSocket socket, Stream destination, CancellationToken cancellationToken)
    {
        var buffer = new byte[ChunkLength];
        var messageLength = 0;
        while (true)
        {
            var result = await socket.ReceiveAsync(buffer, cancellationToken);
            if (result.MessageType == WebSocketMessageType.Close)
            {
                return false;
            }

            await destination.WriteAsync(buffer.AsMemory(0, result.Count), cancellationToken);
            messageLength += result.Count;

            if (result.EndOfMessage)
            {
                if (messageLength == 0)
                {
                    return true;
                }

                messageLength = 0;
            }
        }
    }

    private static async Task<byte[]?> ReceiveBinaryAsync(WebSocket socket, CancellationToken cancellationToken)
    {
        using var message = new MemoryStream();
        var buffer = new byte[256];
        while (true)
        {
            var result = await socket.ReceiveAsync(buffer, cancellationToken);
            if (result.MessageType == WebSocketMessageType.Close)
            {
                return null;
            }

            await message.WriteAsync(buffer.AsMemory(0, result.Count), cancellationToken);
            if (result.EndOfMessage)
            {
                return message.ToArray();
            }
        }
    }
}
