namespace Devlead.Rex.Client.Tests.Unit.Api;

public class RexApiClientTests
{
    private static readonly RexEndpoint Endpoint = new RexEndpoint.NamedPipe("rex-fake");

    [Test]
    public async Task ConnectAsync_Completes_The_Handshake()
    {
        // Given
        await using var server = new FakeRexServer();

        // When
        await using var client = await RexApiClient.ConnectAsync(
            new FakeRexStreamConnector(server), Endpoint, "tests", "1.0.0", CancellationToken.None);

        // Then
        await Verify(new { client.ClientId, Endpoint = client.Endpoint.ToString() });
    }

    [Test]
    public async Task ConnectAsync_Rejects_A_Revision_It_Did_Not_Ask_For()
    {
        // Given
        await using var server = new FakeRexServer { WelcomeRevision = RexApiRevision.Latest + 1 };

        // When
        Task Connect() => RexApiClient.ConnectAsync(new FakeRexStreamConnector(server), Endpoint, "tests", "1.0.0", CancellationToken.None);

        // Then
        await ThrowsTask(Connect).IgnoreStackTrace();
    }

    [Test]
    public async Task ConnectAsync_Fails_When_Unreachable()
    {
        // Given
        await using var server = new FakeRexServer { Reachable = false };

        // When
        Task Connect() => RexApiClient.ConnectAsync(new FakeRexStreamConnector(server), Endpoint, "tests", "1.0.0", CancellationToken.None);

        // Then
        await ThrowsTask(Connect).IgnoreStackTrace();
    }

    [Test]
    public async Task CallAsync_Reads_A_Missing_Payload_As_Empty()
    {
        // Given
        await using var server = new FakeRexServer();
        await using var client = await RexApiClient.ConnectAsync(
            new FakeRexStreamConnector(server), Endpoint, "tests", "1.0.0", CancellationToken.None);

        // When
        var response = await client.CallAsync(new SessionAttachRequest(server.SessionId), CancellationToken.None);

        // Then
        await Verify(new { response, server.Calls });
    }

    [Test]
    public async Task CallAsync_Throws_The_Servers_Error()
    {
        // Given
        await using var server = new FakeRexServer();
        server.Fail(SessionAttachRequest.MethodName, "forbidden", 403, "not your session");
        await using var client = await RexApiClient.ConnectAsync(
            new FakeRexStreamConnector(server), Endpoint, "tests", "1.0.0", CancellationToken.None);

        // When
        Task Attach() => client.CallAsync(new SessionAttachRequest(server.SessionId), CancellationToken.None);

        // Then
        await ThrowsTask(Attach).IgnoreStackTrace();
    }
}
