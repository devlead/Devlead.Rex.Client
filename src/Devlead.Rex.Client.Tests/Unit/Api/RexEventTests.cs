namespace Devlead.Rex.Client.Tests.Unit.Api;

public class RexEventTests
{
    [Test]
    public async Task Parse_Unwraps_Events_As_Rex_Sends_Them()
    {
        // Given, as captured from rex forward new
        string[] messages =
        [
            """{"type":"event","seq":7,"payload":{"type":"session_event","payload":{"session_id":"session:1","event":{"type":"block_closed","payload":{"block_id":"block:2"}}}}}""",
            """{"type":"event","seq":8,"payload":{"type":"session_event","payload":{"session_id":"session:1","event":{"type":"block_event","payload":{"block_id":"block:2","creator_name":"com.superlogical.tunnel","name":"connection_requested","payload":{"ref":"conn:ABC","peer":"127.0.0.1:5000","client":"client:3"}}}}}}""",
            """{"type":"event","seq":9,"payload":{"type":"hosts_changed","payload":{}}}""",
            """{"type":"event","seq":10,"payload":{"type":"session_event","payload":{"event":{"type":"block_closed"}}}}""",
            """{"type":"event","seq":11}""",
        ];

        // When
        var events = messages.Select(message =>
        {
            using var document = JsonDocument.Parse(message);
            return RexEvent.Parse(document.RootElement) switch
            {
                RexEvent.Block block => $"{block.Seq} block {block.SessionId} {block.BlockId} {block.CreatorName} {block.Name} {block.Payload.GetRawText()}",
                RexEvent.Session session => $"{session.Seq} session {session.SessionId} {session.Type} {session.Payload.GetRawText()}",
                RexEvent.Server server => $"{server.Seq} server {server.Type} {server.Payload.GetRawText()}",
                null => "skipped",
            };
        });

        // Then
        await Verify(events);
    }

    [Test]
    public async Task Session_Events_Name_The_Block_And_Why_It_Closed()
    {
        // Given: revision 41 says why, revision 31 doesn't
        string[] messages =
        [
            """{"type":"event","seq":1,"payload":{"type":"session_event","payload":{"session_id":"session:1","event":{"type":"block_closed","payload":{"block_id":"block:2","reason":"request"}}}}}""",
            """{"type":"event","seq":2,"payload":{"type":"session_event","payload":{"session_id":"session:1","event":{"type":"block_closed","payload":{"block_id":"block:3"}}}}}""",
            """{"type":"event","seq":3,"payload":{"type":"session_event","payload":{"session_id":"session:1","event":{"type":"block_owner_changed","payload":{"block_id":"block:4","reason":"ignored"}}}}}""",
        ];

        // When
        var events = messages.Select(message =>
        {
            using var document = JsonDocument.Parse(message);
            var session = (RexEvent.Session)RexEvent.Parse(document.RootElement)!;
            return new { session.Type, session.BlockId, session.BlockClosedReason };
        });

        // Then
        await Verify(events);
    }

    [Test]
    public async Task Subscribe_Receives_The_Events_Of_The_Sessions_The_Client_Attached_To()
    {
        // Given
        await using var server = new FakeRexServer();
        await using var api = await RexApiClient.ConnectAsync(
            new FakeRexStreamConnector(server), new RexEndpoint.NamedPipe("rex-fake"), "tests", "1.0.0", CancellationToken.None);
        var received = new List<RexEvent>();
        using var subscription = api.Subscribe(serverEvent =>
        {
            lock (received)
            {
                received.Add(serverEvent);
            }
        });
        await api.CallAsync(new SessionAttachRequest(server.SessionId), CancellationToken.None);
        var options = JsonSerializer.SerializeToElement(
            new TunnelListenOptions("127.0.0.1", 0, null, null, "localhost:3000"), RexJsonContext.Default.TunnelListenOptions);
        var created = await api.CallAsync(
            new SessionNewBlockRequest(server.SessionId, TunnelListenOptions.Flavor, "fwd -R test", options), CancellationToken.None);

        // When
        using (await server.ConnectToTunnelAsync(created.BlockId!))
        {
            await Eventually.TrueAsync(() => Count(received) == 2, "connection_requested");
        }

        server.Invoke(new BlockCloseRequest(server.SessionId, created.BlockId!));
        await Eventually.TrueAsync(() => Count(received) == 3, "block_closed");
        subscription.Dispose();
        server.Invoke(new SessionDestroyRequest(server.Invoke(new SessionCreateRequest("ignored")).SessionId));

        // Then
        await Verify(received.Select(serverEvent => serverEvent switch
        {
            RexEvent.Block block => $"{block.Seq} {block.Name} {block.Payload.GetRawText()}",
            RexEvent.Session session => $"{session.Seq} {session.Type} {session.Payload.GetRawText()}",
            _ => serverEvent.ToString(),
        })).ScrubLinesWithReplace(PortScrubber.Scrub);
    }

    private static int Count(List<RexEvent> received)
    {
        lock (received)
        {
            return received.Count;
        }
    }
}
