using System.Net;
using System.Net.Sockets;

namespace Devlead.Rex.Client.IntegrationTests;

[RequiresRex]
[SharesMachineWithRex]
public class ForwardingTests
{
    [Test]
    public async Task A_Local_Forward_Carries_A_Connection_To_Its_Target(CancellationToken cancellationToken)
    {
        // Given
        using var echo = new TcpListener(IPAddress.Loopback, 0);
        echo.Start();
        var echoPort = ((IPEndPoint)echo.LocalEndpoint).Port;
        var forwarder = LiveRex.Get<IRexPortForwarder>();

        // When
        var (reply, listed) = await ExchangeAsync(forwarder, echo, echoPort, cancellationToken);

        // Then
        await Assert.That(reply).IsEqualTo("echo:ping\n");
        await Assert.That(listed).IsTrue();
    }

    /// <summary>
    /// Forwards a local port to the echo service and sends a line through it, while the echo serves one connection.
    /// </summary>
    /// <returns>The echo's reply, and whether the forward was listed while it ran.</returns>
    private static async Task<(string Reply, bool Listed)> ExchangeAsync(
        IRexPortForwarder forwarder, TcpListener echo, int echoPort, CancellationToken cancellationToken)
    {
        var serving = EchoOnceAsync(echo, cancellationToken);
        try
        {
            await using var run = await forwarder.StartAsync(
                [RexForward.ParseLocal($"127.0.0.1:0:127.0.0.1:{echoPort}")], cancellationToken: cancellationToken);
            var listen = (RexSocketAddress.Tcp)run.Forwards[0].Listen;

            using var client = new TcpClient();
            await client.ConnectAsync(IPAddress.Loopback, listen.Port, cancellationToken);
            var stream = client.GetStream();
            await stream.WriteAsync("ping\n"u8.ToArray(), cancellationToken);
            client.Client.Shutdown(SocketShutdown.Send);
            using var reader = new StreamReader(stream);
            var reply = await reader.ReadToEndAsync(cancellationToken);

            var forwards = await forwarder.ListAsync(cancellationToken: cancellationToken);
            return (reply, forwards.Any(forward => forward.BlockId == run.Forwards[0].BlockId));
        }
        finally
        {
            echo.Stop();
            await serving.ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        }
    }

    private static async Task EchoOnceAsync(TcpListener listener, CancellationToken cancellationToken)
    {
        using var socket = await listener.AcceptSocketAsync(cancellationToken);
        using var stream = new NetworkStream(socket);
        using var reader = new StreamReader(stream);
        var received = await reader.ReadToEndAsync(cancellationToken);
        await stream.WriteAsync(System.Text.Encoding.ASCII.GetBytes("echo:" + received), cancellationToken);
        socket.Shutdown(SocketShutdown.Send);
    }
}
