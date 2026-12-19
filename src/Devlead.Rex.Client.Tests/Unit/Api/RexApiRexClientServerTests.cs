namespace Devlead.Rex.Client.Tests.Unit.Api;

public class RexApiRexClientServerTests
{
    [Test]
    public async Task GetServerStatusAsync_Reads_Status_And_Version_On_Every_Revision()
    {
        // Given
        var statuses = new Dictionary<int, object>();

        foreach (var (revision, version) in new[] { (31, "1.0.1"), (41, "1.0.2-preview.3"), (57, "1.1.0-preview.1") })
        {
            var (factory, server) = ServiceProviderFixture.GetRequiredService<IRexClientFactory, FakeRexServer>(
                services => services.AddFakeRexServer(fake =>
                {
                    (fake.ApiRevision, fake.RexVersion) = (revision, version);
                    fake.AddPlugin("notes", "com.example.notes.page", "Notes");
                    fake.NetworkPlugins.Add(new("foo", "needs_login", ["foo://studio"], AuthUrl: "https://foo.example/login"));
                }));
            await using var client = await factory.CreateAsync(forceCli: false, CancellationToken.None);

            // When
            var status = await client.GetServerStatusAsync(CancellationToken.None);
            statuses[revision] = new { status, server.Calls };
        }

        // Then
        await Verify(statuses);
    }
}
