namespace Devlead.Rex.Client.Sample.Hosting;

/// <summary>
/// Connects straight to the Rex API, for what <see cref="IRexClient"/> doesn't wrap: listing sessions and hosts, and
/// events.
/// </summary>
public sealed class RexApiConnection(RexHostResolver hosts, IRexStreamConnector connector)
{
    private static readonly string Version = typeof(RexApiConnection).Assembly.GetName().Version?.ToString() ?? "0.0.0";

    /// <param name="host">A label from <c>rex hosts</c>, an address, or null for the server this terminal belongs to.</param>
    /// <param name="revision">The API revisions to accept, or null for <see cref="RexApiRevision.Default"/>.</param>
    /// <param name="cancellationToken">Cancels connecting.</param>
    public async Task<RexApiClient> ConnectAsync(string? host, RexApiRevision? revision, CancellationToken cancellationToken)
    {
        var endpoint = await hosts.ResolveAsync(host, cancellationToken);
        return await RexApiClient.ConnectAsync(connector, endpoint, new RexConnectOptions("rexsample", Version, Revision: revision), cancellationToken);
    }
}
