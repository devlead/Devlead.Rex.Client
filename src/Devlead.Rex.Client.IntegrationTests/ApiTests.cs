namespace Devlead.Rex.Client.IntegrationTests;

[RequiresRex]
public class ApiTests
{
    [Test]
    public async Task Direct_Calls_List_This_Terminals_Session_And_The_Known_Hosts(CancellationToken cancellationToken)
    {
        // Given
        var endpoint = await LiveRex.Get<RexHostResolver>().ResolveAsync(null, cancellationToken);
        await using var api = await RexApiClient.ConnectAsync(LiveRex.Get<IRexStreamConnector>(), endpoint, "rexclient-it", "1.0.0", cancellationToken);

        // When
        var resolved = await api.CallAsync(new TargetResolveRequest(["session"], [LiveRex.Block]), cancellationToken);
        var sessions = await api.CallAsync(new SessionListRequest(), cancellationToken);
        var hosts = await api.CallAsync(new HostsListRequest(), cancellationToken);

        // Then
        await Assert.That(resolved.Results).Count().IsEqualTo(1);
        await Assert.That(sessions.Sessions).IsNotNull();
        await Assert.That(sessions.Sessions!.Select(session => session.SessionId)).Contains(resolved.Results[0].Target!.SessionId!);
        await Assert.That(hosts.Hosts).IsNotNull();
    }
}
