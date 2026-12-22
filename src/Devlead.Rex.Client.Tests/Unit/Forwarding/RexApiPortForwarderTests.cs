using System.Net;
using System.Net.Sockets;
using Devlead.Rex.Client.Forwarding;

namespace Devlead.Rex.Client.Tests.Unit.Forwarding;

public class RexApiPortForwarderTests
{
    [Test]
    public async Task StartAsync_Forwards_Local_Connections_Through_A_Dial_Tunnel()
    {
        // Given
        await using var echo = new LoopbackEcho();
        var (forwarder, server) = ServiceProviderFixture.GetRequiredService<IRexPortForwarder, FakeRexServer>();
        await using var _ = server;
        await using var run = await forwarder.StartAsync([RexForward.ParseLocal($"0:{echo.Target}")]);
        var port = ListenPort(run, 0);

        // When
        var replies = await Task.WhenAll(LoopbackEcho.ExchangeAsync(port, "one\n"), LoopbackEcho.ExchangeAsync(port, "two\n"));
        await Eventually.TrueAsync(() => server.Transfers.Count == 2, "both tunnel streams to end");

        // Then
        await Verify(new { run.SessionId, Forwards = Describe(run), replies, server.Tunnels, server.Transfers })
            .ScrubLinesWithReplace(PortScrubber.Scrub);
    }

    [Test]
    public async Task StartAsync_Forwards_Remote_Connections_To_This_Machine()
    {
        // Given
        await using var echo = new LoopbackEcho();
        var (forwarder, server) = ServiceProviderFixture.GetRequiredService<IRexPortForwarder, FakeRexServer>();
        await using var _ = server;
        await using var run = await forwarder.StartAsync([RexForward.ParseRemote($"0:{echo.Target}")]);

        // When
        using var connection = await server.ConnectToTunnelAsync(run.Forwards[0].BlockId);
        var reply = await LoopbackEcho.ExchangeAsync(connection, "from the server\n");
        await Eventually.TrueAsync(() => server.Transfers.Count == 1, "the tunnel stream to end");

        // Then
        await Verify(new { Forwards = Describe(run), reply, server.Tunnels, server.Transfers })
            .ScrubLinesWithReplace(PortScrubber.Scrub);
    }

    [Test]
    public async Task StartAsync_Resets_A_Local_Connection_When_The_Target_Refuses_It()
    {
        // Given
        var (forwarder, server) = ServiceProviderFixture.GetRequiredService<IRexPortForwarder, FakeRexServer>();
        await using var _ = server;
        await using var run = await forwarder.StartAsync([RexForward.ParseLocal($"0:127.0.0.1:{LoopbackEcho.UnusedPort()}")]);

        // When
        var reply = await LoopbackEcho.ExchangeAsync(ListenPort(run, 0));

        // Then
        await Verify(new { reply, server.Transfers }).ScrubLinesWithReplace(PortScrubber.Scrub);
    }

    [Test]
    public async Task StartAsync_Resets_A_Remote_Connection_When_Nothing_Listens_Here()
    {
        // Given
        var (forwarder, server) = ServiceProviderFixture.GetRequiredService<IRexPortForwarder, FakeRexServer>();
        await using var _ = server;
        await using var run = await forwarder.StartAsync([RexForward.ParseRemote($"0:127.0.0.1:{LoopbackEcho.UnusedPort()}")]);

        // When
        string reply;
        try
        {
            using var connection = await server.ConnectToTunnelAsync(run.Forwards[0].BlockId);
            reply = await LoopbackEcho.ExchangeAsync(connection);
        }
        catch (SocketException ex) when (ex.SocketErrorCode is SocketError.ConnectionReset)
        {
            // On Linux the reset can come before the connect has finished, and the connect reports it.
            reply = "reset";
        }

        await Eventually.TrueAsync(() => server.Transfers.Count == 1, "the tunnel stream to end");

        // Then
        await Verify(new { reply, server.Transfers }).ScrubLinesWithReplace(PortScrubber.Scrub);
    }

    [Test]
    public async Task DisposeAsync_Closes_The_Blocks_And_Stops_Listening()
    {
        // Given
        await using var echo = new LoopbackEcho();
        var (forwarder, server) = ServiceProviderFixture.GetRequiredService<IRexPortForwarder, FakeRexServer>();
        await using var _ = server;
        var run = await forwarder.StartAsync([RexForward.ParseLocal($"0:{echo.Target}"), RexForward.ParseRemote($"0:{echo.Target}")]);
        var port = ListenPort(run, 0);

        // When
        await run.DisposeAsync();

        // Then
        await Assert.That(server.Tunnels).IsEmpty();
        await Assert.That(run.Completion.IsCompletedSuccessfully).IsTrue();
        await Assert.That(() => LoopbackEcho.ExchangeAsync(port)).Throws<SocketException>();
    }

    [Test]
    public async Task Completion_Ends_When_Every_Block_Was_Closed_On_The_Server()
    {
        // Given
        await using var echo = new LoopbackEcho();
        var (forwarder, server) = ServiceProviderFixture.GetRequiredService<IRexPortForwarder, FakeRexServer>();
        await using var _ = server;
        await using var run = await forwarder.StartAsync([RexForward.ParseLocal($"0:{echo.Target}"), RexForward.ParseRemote($"0:{echo.Target}")]);
        var port = ListenPort(run, 0);

        // When
        server.Invoke(new BlockCloseRequest(server.SessionId, run.Forwards[0].BlockId));
        await Eventually.TrueAsync(() => !CanConnect(port), "the closed forward to stop listening");
        var stillRunning = !run.Completion.IsCompleted;
        server.Invoke(new BlockCloseRequest(server.SessionId, run.Forwards[1].BlockId));
        await run.Completion.WaitAsync(TimeSpan.FromSeconds(15));

        // Then
        await Assert.That(stillRunning).IsTrue();
        await Assert.That(run.Completion.IsCompletedSuccessfully).IsTrue();
    }

    [Test]
    public async Task Completion_Faults_When_The_Session_Is_Destroyed()
    {
        // Given
        await using var echo = new LoopbackEcho();
        var (forwarder, server) = ServiceProviderFixture.GetRequiredService<IRexPortForwarder, FakeRexServer>();
        await using var _ = server;
        var session = server.Invoke(new SessionCreateRequest("forwards")).SessionId;
        await using var run = await forwarder.StartAsync([RexForward.ParseRemote($"0:{echo.Target}")], new RexForwardOptions(Session: session));

        // When
        server.Invoke(new SessionDestroyRequest(session));
        Task Completion() => run.Completion.WaitAsync(TimeSpan.FromSeconds(15));

        // Then
        await ThrowsTask(Completion).IgnoreStackTrace();
    }

    [Test]
    public async Task StartAsync_Resumes_The_Client_When_The_Connection_Drops()
    {
        // Given
        await using var echo = new LoopbackEcho();
        var (forwarder, server, time) = ServiceProviderFixture.GetRequiredService<IRexPortForwarder, FakeRexServer, FakeTimeProvider>();
        await using var _ = server;
        await using var run = await forwarder.StartAsync([RexForward.ParseLocal($"0:{echo.Target}"), RexForward.ParseRemote($"0:{echo.Target}")]);
        var clientId = run.ClientId;
        var callsBefore = server.Calls.Count;

        // When
        server.DropConnections();
        await ReconnectedAsync(run, time);
        var local = await LoopbackEcho.ExchangeAsync(ListenPort(run, 0));
        using var connection = await server.ConnectToTunnelAsync(run.Forwards[1].BlockId);
        var remote = await LoopbackEcho.ExchangeAsync(connection);

        // Then
        await Verify(new
        {
            SameClient = run.ClientId == clientId,
            local,
            remote,
            Owners = server.Tunnels.Select(tunnel => tunnel.Owner),
            CallsAfterTheDrop = server.Calls.Skip(callsBefore).Select(call => call.Method).Where(method => method != DataConnectRequest.MethodName),
        });
    }

    [Test]
    public async Task StartAsync_Takes_Its_Blocks_Back_When_The_Server_Forgot_The_Client()
    {
        // Given
        await using var echo = new LoopbackEcho();
        var (forwarder, server, connector, time) = ServiceProviderFixture.GetRequiredService<IRexPortForwarder, FakeRexServer, FakeRexStreamConnector, FakeTimeProvider>();
        await using var _ = server;
        await using var run = await forwarder.StartAsync([RexForward.ParseLocal($"0:{echo.Target}")]);

        // When
        connector.Reachable = false;
        server.DropConnections();
        await Eventually.TrueAsync(() => server.ConnectedClients.Count == 0, "the connection to drop");
        server.ForgetLostClients();
        connector.Reachable = true;
        await ReconnectedAsync(run, time);
        var reply = await LoopbackEcho.ExchangeAsync(ListenPort(run, 0));

        // Then
        await Verify(new { run.ClientId, reply, Owners = server.Tunnels.Select(tunnel => tunnel.Owner) });
    }

    [Test]
    public async Task StartAsync_Takes_Over_The_Block_This_Machine_Left_Behind()
    {
        // Given
        await using var echo = new LoopbackEcho();
        var (first, server, firstConnector, time) = ServiceProviderFixture.GetRequiredService<IRexPortForwarder, FakeRexServer, FakeRexStreamConnector, FakeTimeProvider>();
        await using var _ = server;
        var second = ServiceProviderFixture.GetRequiredService<IRexPortForwarder>(services => services.AddFakeRexServer(server));
        var forward = RexForward.ParseRemote($"0:{echo.Target}");
        await using var leftBehind = await first.StartAsync([forward]);
        firstConnector.Reachable = false;
        server.DropConnections();
        await Eventually.TrueAsync(() => server.ConnectedClients.Count == 0, "the first run to lose its connection");

        // When
        await using var run = await second.StartAsync([forward]);
        using var connection = await server.ConnectToTunnelAsync(run.Forwards[0].BlockId);
        var reply = await LoopbackEcho.ExchangeAsync(connection);
        firstConnector.Reachable = true;
        await ReconnectedAsync(leftBehind, time);
        await leftBehind.Completion.WaitAsync(TimeSpan.FromSeconds(15));

        // Then
        await Verify(new
        {
            SameBlock = run.Forwards[0].BlockId == leftBehind.Forwards[0].BlockId,
            run.Forwards[0].TookOver,
            reply,
            server.Tunnels,
            TheFirstRunStopped = leftBehind.Completion.IsCompletedSuccessfully,
        }).ScrubLinesWithReplace(PortScrubber.Scrub);
    }

    [Test]
    public async Task StartAsync_Makes_The_Agent_The_SSH_Agent_Of_The_Session()
    {
        // Given
        var (forwarder, server) = ServiceProviderFixture.GetRequiredService<IRexPortForwarder, FakeRexServer>();
        await using var _ = server;

        // When
        await using var run = await forwarder.StartAsync([new RexForward.SshAgent("/run/ssh-agent.sock")]);

        // Then
        await Verify(new { Forwards = Describe(run), server.Tunnels });
    }

    [Test]
    public async Task ListAsync_And_CloseAsync_Show_And_Close_Forwards_As_Rex_Forward_Does()
    {
        // Given
        await using var echo = new LoopbackEcho();
        var (running, server, connector) = ServiceProviderFixture.GetRequiredService<IRexPortForwarder, FakeRexServer, FakeRexStreamConnector>();
        await using var _ = server;
        var forwarder = ServiceProviderFixture.GetRequiredService<IRexPortForwarder>(services => services.AddFakeRexServer(server));
        await using var run = await running.StartAsync([RexForward.ParseLocal($"0:{echo.Target}"), RexForward.ParseRemote($"0:{echo.Target}")]);

        // When
        var active = await forwarder.ListAsync();
        connector.Reachable = false;
        server.DropConnections();
        await Eventually.TrueAsync(() => server.ConnectedClients.Count == 0, "the run to lose its connection");
        var away = await forwarder.ListAsync();
        server.ForgetLostClients();
        var orphaned = await forwarder.ListAsync(allSessions: true);
        var closed = await forwarder.CloseAsync([run.Forwards[0].BlockId[^6..]]);
        var closedOrphans = await forwarder.CloseOrphanedAsync();
        var left = await forwarder.ListAsync();

        // Then
        await Verify(new { active, away, orphaned, closed, closedOrphans, left }).ScrubLinesWithReplace(PortScrubber.Scrub);
    }

    [Test]
    public async Task CloseAsync_Needs_An_ID_That_Names_One_Forward()
    {
        // Given
        await using var echo = new LoopbackEcho();
        var (forwarder, server) = ServiceProviderFixture.GetRequiredService<IRexPortForwarder, FakeRexServer>();
        await using var _ = server;
        await using var run = await forwarder.StartAsync([RexForward.ParseRemote($"0:{echo.Target}"), RexForward.ParseRemote($"0:{echo.Target}")]);

        // When
        Task Close() => forwarder.CloseAsync(["0"]);

        // Then
        await ThrowsTask(Close).IgnoreStackTrace();
        await Assert.That(server.Tunnels.Count).IsEqualTo(2);
    }

    [Test]
    public async Task StartAsync_Fails_When_The_Server_Refuses_A_Forward()
    {
        // Given
        await using var echo = new LoopbackEcho();
        var (forwarder, server) = ServiceProviderFixture.GetRequiredService<IRexPortForwarder, FakeRexServer>();
        await using var _ = server;
        server.Fail(SessionNewBlockRequest.MethodName, "bad_request", 400, "the fake refuses");

        // When
        Task Start() => forwarder.StartAsync([RexForward.ParseLocal($"0:{echo.Target}"), RexForward.ParseRemote($"0:{echo.Target}")]);

        // Then
        await ThrowsTask(Start).IgnoreStackTrace().ScrubLinesWithReplace(PortScrubber.Scrub);
        await Assert.That(server.Tunnels).IsEmpty();
    }

    [Test]
    public async Task StartAsync_Fails_When_The_Server_Can_Not_Be_Reached()
    {
        // Given
        var (forwarder, server) = ServiceProviderFixture.GetRequiredService<IRexPortForwarder, FakeRexServer>();
        await using var _ = server;
        server.Reachable = false;

        // When
        Task Start() => forwarder.StartAsync([RexForward.ParseRemote("0:localhost:80")]);

        // Then
        await ThrowsTask(Start).IgnoreStackTrace();
    }

    [Test]
    public async Task StartAsync_Fails_For_A_Session_The_Server_Does_Not_Have()
    {
        // Given
        var (forwarder, server) = ServiceProviderFixture.GetRequiredService<IRexPortForwarder, FakeRexServer>();
        await using var _ = server;

        // When
        Task Start() => forwarder.StartAsync([RexForward.ParseRemote("0:localhost:80")], new RexForwardOptions(Session: "missing"));

        // Then
        await ThrowsTask(Start).IgnoreStackTrace();
        await Assert.That(server.Tunnels).IsEmpty();
    }

    /// <summary>Moves time on, for the run's backoff, until it has reconnected.</summary>
    private static Task ReconnectedAsync(RexForwardRun run, FakeTimeProvider time)
        => Eventually.TrueAsync(
            () =>
            {
                time.Advance(TimeSpan.FromSeconds(1));
                return run.Reconnects == 1;
            },
            "the run to reconnect");

    private static IEnumerable<string> Describe(RexForwardRun run)
        => run.Forwards.Select(started => $"{started.Forward.Spec} with {started.BlockId}, listening on {started.Listen} (took over: {started.TookOver})");

    private static int ListenPort(RexForwardRun run, int index) => ((RexSocketAddress.Tcp)run.Forwards[index].Listen).Port;

    private static bool CanConnect(int port)
    {
        using var socket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
        try
        {
            socket.Connect(new IPEndPoint(IPAddress.Loopback, port));
            return true;
        }
        catch (SocketException)
        {
            return false;
        }
    }
}
