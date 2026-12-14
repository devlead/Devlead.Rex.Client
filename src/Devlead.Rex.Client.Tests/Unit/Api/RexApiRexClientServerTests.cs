namespace Devlead.Rex.Client.Tests.Unit.Api;

public class RexApiRexClientServerTests
{
    [Test]
    public async Task GetServerStatusAsync_Reads_Status_And_Version_On_Every_Revision()
    {
        // Given
        var statuses = new Dictionary<int, object>();

        foreach (var revision in new[] { 31, 41 })
        {
            var (factory, server) = ServiceProviderFixture.GetRequiredService<IRexClientFactory, FakeRexServer>(
                services => services.AddFakeRexServer(fake => (fake.ApiRevision, fake.RexVersion) = (revision, revision == 31 ? "1.0.1" : "1.0.2-preview.3")));
            await using var client = await factory.CreateAsync(forceCli: false, CancellationToken.None);

            // When
            var status = await client.GetServerStatusAsync(CancellationToken.None);
            statuses[revision] = new { status, server.Calls };
        }

        // Then
        await Verify(statuses);
    }
}
