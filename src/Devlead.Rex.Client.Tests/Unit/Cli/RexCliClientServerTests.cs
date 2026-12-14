namespace Devlead.Rex.Client.Tests.Unit.Cli;

public class RexCliClientServerTests
{
    [Test]
    public async Task GetServerStatusAsync_Runs_Rex_Server_Status_Once_For_The_Revision_Too()
    {
        // Given
        var (factory, runner) = ServiceProviderFixture.GetRequiredService<IRexClientFactory, FakeRexCliRunner>(
            services => services.AddFakeRexServer(fake => (fake.ApiRevision, fake.RexVersion) = (31, "1.0.1")));
        await using var client = await factory.CreateAsync(forceCli: true, CancellationToken.None);

        // When
        var status = await client.GetServerStatusAsync(CancellationToken.None);
        var revision = await client.GetApiRevisionAsync(CancellationToken.None);

        // Then
        await Verify(new { status, revision, runner.Invocations });
    }
}
