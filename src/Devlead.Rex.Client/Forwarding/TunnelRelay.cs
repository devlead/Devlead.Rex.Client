using System.Buffers;
using System.Net.Sockets;
using System.Net.WebSockets;
using System.Runtime.CompilerServices;
using Devlead.Rex.Client.Api.Data;

namespace Devlead.Rex.Client.Forwarding;

/// <summary>
/// Relays one forwarded connection: a local socket and a tunnel's rex.data.bytes.v1 stream, both ways.
/// </summary>
/// <remarks>
/// Captured from the rex CLI: a half-close on either side is a half-close on the other (an empty binary message on the
/// stream, a shutdown of sending on the socket). Once both sides have half-closed, the side that did so last closes the
/// stream with 1000 and the other answers. A stream the server ends with another status, such as 1001 "data provider
/// canceled" for a dial to a port nobody listens on, resets the local connection, and a local connection that fails
/// aborts the stream, which resets the connection on the server.
/// </remarks>
internal static class TunnelRelay
{
    private const int BufferLength = 64 * 1024;

    // Which half-close happened first: none yet, the local connection's, or the server's.
    private const int NoHalfClose = 0, LocalHalfClosed = 1, ServerHalfClosed = 2;

    // After both half-closes the close follows at once, so waiting long only hides a server that went away.
    private static readonly TimeSpan CloseTimeout = TimeSpan.FromSeconds(10);

    /// <summary>Relays until both sides end, then closes the stream; the caller disposes both.</summary>
    public static async Task RelayAsync(Socket socket, RexDataConnection data, CancellationToken cancellationToken)
    {
        using var relay = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        var firstHalfClose = new StrongBox<int>(NoHalfClose);
        var up = PumpUpAsync(socket, data, firstHalfClose, relay.Token);
        var down = PumpDownAsync(socket, data, firstHalfClose, relay.Token);

        try
        {
            var first = await Task.WhenAny(up, down);
            if (first == down && await down)
            {
                // The server closed the whole stream, so nothing more goes up.
                await relay.CancelAsync();
                await up.ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
                End(socket, data.CloseEnd);
                await CloseQuietlyAsync(data);
                return;
            }

            if (first.IsFaulted || first.IsCanceled)
            {
                await first;
            }

            // The half-close that happened first decides who closes, not the pump that finished first: a thread
            // preempted between passing on a half-close and finishing lets the answer to it finish first.
            if (Volatile.Read(ref firstHalfClose.Value) == ServerHalfClosed)
            {
                // The server half-closed first, so this side closes once the local end is done too.
                await down;
                await up;
                await CloseQuietlyAsync(data);
                return;
            }

            await up;
            if (await down)
            {
                End(socket, data.CloseEnd);
                await CloseQuietlyAsync(data);
                return;
            }

            // This side half-closed first, so the server closes; waiting for it answers it.
            using var timeout = new CancellationTokenSource(CloseTimeout);
            using var linked = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, timeout.Token);
            await data.WaitForEndAsync(linked.Token);
        }
        catch (Exception ex) when (ex is SocketException or IOException or WebSocketException or ObjectDisposedException
            || (ex is OperationCanceledException && !cancellationToken.IsCancellationRequested))
        {
            await relay.CancelAsync();
            await Task.WhenAll(up, down).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
            Reset(socket);
        }
        catch (OperationCanceledException)
        {
            await Task.WhenAll(up, down).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
            Reset(socket);
            throw;
        }
    }

    /// <summary>Closes a local connection at once with a reset, as rex does when a forward breaks.</summary>
    public static void Reset(Socket socket)
    {
        try
        {
            socket.LingerState = new LingerOption(enable: true, seconds: 0);
        }
        catch (Exception ex) when (ex is SocketException or ObjectDisposedException)
        {
        }

        socket.Close();
    }

    /// <summary>Local socket to stream; at the local end of input, half-closes the stream.</summary>
    /// <param name="socket">The local connection.</param>
    /// <param name="data">The tunnel's stream.</param>
    /// <param name="firstHalfClose">Claimed at the local half-close, before it's passed on, unless the server's came first.</param>
    /// <param name="cancellationToken">Stops relaying.</param>
    private static async Task PumpUpAsync(
        Socket socket, RexDataConnection data, StrongBox<int> firstHalfClose, CancellationToken cancellationToken)
    {
        await Task.Yield();
        var buffer = ArrayPool<byte>.Shared.Rent(BufferLength);
        try
        {
            while (true)
            {
                var read = await socket.ReceiveAsync(buffer.AsMemory(0, BufferLength), SocketFlags.None, cancellationToken);
                if (read == 0)
                {
                    Interlocked.CompareExchange(ref firstHalfClose.Value, LocalHalfClosed, NoHalfClose);
                    await data.CompleteInputAsync(cancellationToken);
                    return;
                }

                await data.WriteAsync(buffer.AsMemory(0, read), cancellationToken);
            }
        }
        finally
        {
            ArrayPool<byte>.Shared.Return(buffer);
        }
    }

    /// <summary>
    /// Stream to local socket; at the server's half-close, shuts down sending on the socket.
    /// </summary>
    /// <param name="socket">The local connection.</param>
    /// <param name="data">The tunnel's stream.</param>
    /// <param name="firstHalfClose">Claimed at the server's half-close, before it's passed on, unless the local one came first.</param>
    /// <param name="cancellationToken">Stops relaying.</param>
    /// <returns>True if the server closed the whole stream, false for a half-close.</returns>
    private static async Task<bool> PumpDownAsync(
        Socket socket, RexDataConnection data, StrongBox<int> firstHalfClose, CancellationToken cancellationToken)
    {
        await Task.Yield();
        var buffer = ArrayPool<byte>.Shared.Rent(BufferLength);
        try
        {
            while (true)
            {
                var read = await data.ReadAsync(buffer.AsMemory(0, BufferLength), cancellationToken);
                if (read == 0)
                {
                    if (data.CloseEnd is not null)
                    {
                        return true;
                    }

                    Interlocked.CompareExchange(ref firstHalfClose.Value, ServerHalfClosed, NoHalfClose);
                    socket.Shutdown(SocketShutdown.Send);
                    return false;
                }

                var sent = 0;
                while (sent < read)
                {
                    sent += await socket.SendAsync(buffer.AsMemory(sent, read - sent), SocketFlags.None, cancellationToken);
                }
            }
        }
        finally
        {
            ArrayPool<byte>.Shared.Return(buffer);
        }
    }

    /// <summary>Ends the local connection the way the server ended the stream: cleanly for ok, with a reset otherwise.</summary>
    private static void End(Socket socket, RexStreamEnd? end)
    {
        if (end is RexStreamEnd.Ok)
        {
            try
            {
                socket.Shutdown(SocketShutdown.Both);
            }
            catch (SocketException)
            {
            }

            socket.Close();
        }
        else
        {
            Reset(socket);
        }
    }

    private static async Task CloseQuietlyAsync(RexDataConnection data)
    {
        using var timeout = new CancellationTokenSource(CloseTimeout);
        try
        {
            await data.CloseAsync(timeout.Token);
        }
        catch (OperationCanceledException)
        {
        }
    }
}
