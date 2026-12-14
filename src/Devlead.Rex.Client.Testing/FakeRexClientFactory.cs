namespace Devlead.Rex.Client.Testing;

/// <summary>
/// Hands out <see cref="FakeRexClient"/>s for a <see cref="FakeRexServer"/>, accepting the revisions
/// <see cref="RexClientOptions.Revision"/> sets.
/// </summary>
public sealed class FakeRexClientFactory(FakeRexServer server, RexClientOptions? options = null) : IRexClientFactory
{
    public Task<IRexClient> CreateAsync(bool forceCli, CancellationToken cancellationToken)
        => Task.FromResult<IRexClient>(new FakeRexClient(server, options?.Revision));
}
