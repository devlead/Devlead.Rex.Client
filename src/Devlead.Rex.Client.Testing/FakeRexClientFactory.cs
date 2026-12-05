namespace Devlead.Rex.Client.Testing;

/// <summary>
/// Hands out <see cref="FakeRexClient"/>s for a <see cref="FakeRexServer"/>.
/// </summary>
public sealed class FakeRexClientFactory(FakeRexServer server) : IRexClientFactory
{
    public Task<IRexClient> CreateAsync(bool forceCli, CancellationToken cancellationToken)
        => Task.FromResult<IRexClient>(new FakeRexClient(server));
}
