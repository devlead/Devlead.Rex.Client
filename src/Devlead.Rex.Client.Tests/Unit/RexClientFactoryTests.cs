namespace Devlead.Rex.Client.Tests.Unit;

public class RexClientFactoryTests
{
    [Test]
    public async Task CreateAsync_Picks_The_Api_And_Falls_Back_To_The_Cli()
    {
        // Given
        static async Task<string> TransportAsync(bool forceCli, Func<IServiceCollection, IServiceCollection>? configure = null)
        {
            var factory = ServiceProviderFixture.GetRequiredService<IRexClientFactory>(configure);
            await using var client = await factory.CreateAsync(forceCli, CancellationToken.None);
            return client.Transport;
        }

        // When
        var transports = new
        {
            Reachable = await TransportAsync(forceCli: false),
            Forced = await TransportAsync(forceCli: true),
            Unreachable = await TransportAsync(forceCli: false, services => services.AddFakeRexServer(fake => fake.Reachable = false)),
            NoServer = await TransportAsync(forceCli: false, services => services.AddSingleton(new RexEnvironment("block:1", null))),
        };

        // Then
        await Verify(transports);
    }
}
