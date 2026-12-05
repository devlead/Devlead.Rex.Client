using System.Net.Sockets;
using System.Net.WebSockets;
using System.Security.Cryptography;
using Devlead.Rex.Client.Api;
using Devlead.Rex.Client.Api.Data;
using Devlead.Rex.Client.Api.Protocol;

namespace Devlead.Rex.Client.Forwarding;

public sealed partial class RexForwardRun
{
    /// <summary>The data ref of a -L connection: conn: and 26 base32 characters, as the rex CLI names them.</summary>
    internal const string ConnectionRefPrefix = "conn:";

    // A connection made while the run reconnects waits this long for it before it's reset.
    private static readonly TimeSpan ReconnectWait = TimeSpan.FromSeconds(10);

    /// <summary>Accepts -L connections until the forward stops.</summary>
    private async Task AcceptAsync(RunningForward forwarding)
    {
        await Task.Yield();
        try
        {
            while (true)
            {
                var socket = await forwarding.Listener!.AcceptAsync(forwarding.Stopping);
                Track(ServeLocalAsync(forwarding, socket));
            }
        }
        catch (Exception ex) when (ex is OperationCanceledException or SocketException or ObjectDisposedException)
        {
            // The forward stopped, which closed its listener.
        }
    }

    /// <summary>A -L connection: a new stream from the dial tunnel, which connects to the target on the server.</summary>
    private async Task ServeLocalAsync(RunningForward forwarding, Socket socket)
    {
        await Task.Yield();
        using (socket)
        {
            try
            {
                var current = await ready.Task.WaitAsync(ReconnectWait, time, forwarding.Stopping);
                var ticket = await current.CallAsync(
                    new DataConnectRequest(SessionId, forwarding.BlockId, NewConnectionRef(), RexDataConnection.BytesSubprotocol),
                    forwarding.Stopping);
                await using var data = await RexDataConnection.OpenAsync(
                    connector, current.Endpoint, ticket.Ticket, RexDataConnection.BytesSubprotocol, forwarding.Stopping);
                await TunnelRelay.RelayAsync(socket, data, forwarding.Stopping);
            }
            catch (Exception ex) when (IsConnectionFailure(ex))
            {
                LogConnectionFailed(forwarding.Started.Forward.Spec, ex.Message);
                TunnelRelay.Reset(socket);
            }
        }
    }

    /// <summary>
    /// A -R or SSH agent connection the server accepted: its stream, then the connection to the target on this machine.
    /// A target nobody listens on aborts the stream, which resets the connection on the server.
    /// </summary>
    private async Task ServeRemoteAsync(RunningForward forwarding, string dataRef)
    {
        await Task.Yield();
        try
        {
            var current = await ready.Task.WaitAsync(ReconnectWait, time, forwarding.Stopping);
            var ticket = await current.CallAsync(
                new DataConnectRequest(SessionId, forwarding.BlockId, dataRef, RexDataConnection.BytesSubprotocol),
                forwarding.Stopping);
            await using var data = await RexDataConnection.OpenAsync(
                connector, current.Endpoint, ticket.Ticket, RexDataConnection.BytesSubprotocol, forwarding.Stopping);

            var target = forwarding.Started.Forward switch
            {
                RexForward.Remote remote => remote.Target,
                RexForward.SshAgent agent => new RexSocketAddress.UnixSocket(agent.AgentPath),
                _ => throw new InvalidOperationException("Only listen tunnels request connections."),
            };

            using var socket = await LocalConnector.ConnectAsync(target, forwarding.Stopping);
            await TunnelRelay.RelayAsync(socket, data, forwarding.Stopping);
        }
        catch (Exception ex) when (IsConnectionFailure(ex))
        {
            LogConnectionFailed(forwarding.Started.Forward.Spec, ex.Message);
        }
    }

    private static bool IsConnectionFailure(Exception ex)
        => ex is SocketException or IOException or WebSocketException or ObjectDisposedException or TimeoutException
            or RexApiException or RexProtocolException or RexDataRejectedException or OperationCanceledException;

    /// <summary>Keeps a connection's task, so disposing waits for it.</summary>
    private void Track(Task task)
    {
        connections.TryAdd(task, 0);
        _ = ForgetAsync(task);
    }

    private async Task ForgetAsync(Task task)
    {
        await task.ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        connections.TryRemove(task, out _);
    }

    internal static string NewConnectionRef()
    {
        Span<byte> bytes = stackalloc byte[16];
        RandomNumberGenerator.Fill(bytes);
        return ConnectionRefPrefix + Base32(bytes);
    }

    /// <summary>RFC 4648 base32 without padding: 16 bytes make 26 characters.</summary>
    private static string Base32(ReadOnlySpan<byte> bytes)
    {
        const string Alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZ234567";
        var text = new StringBuilder((bytes.Length * 8 + 4) / 5);
        var buffer = 0;
        var bits = 0;
        foreach (var value in bytes)
        {
            buffer = (buffer << 8) | value;
            bits += 8;
            while (bits >= 5)
            {
                bits -= 5;
                text.Append(Alphabet[(buffer >> bits) & 31]);
            }
        }

        if (bits > 0)
        {
            text.Append(Alphabet[(buffer << (5 - bits)) & 31]);
        }

        return text.ToString();
    }
}
