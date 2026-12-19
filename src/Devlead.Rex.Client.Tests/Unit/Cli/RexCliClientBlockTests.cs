namespace Devlead.Rex.Client.Tests.Unit.Cli;

public class RexCliClientBlockTests
{
    [Test]
    public async Task NewBlockAsync_Runs_Rex_Block_New_With_The_Host()
    {
        // Given
        var (factory, server, runner) = ServiceProviderFixture.GetRequiredService<IRexClientFactory, FakeRexServer, FakeRexCliRunner>(
            services => services.AddFakeRexServer(fake => fake.AddHost("Studio", "studio.example.ts.net")));
        await using var client = await factory.CreateAsync(forceCli: true, CancellationToken.None);

        // When
        var terminal = await client.NewBlockAsync(
            server.HostBlock, RexSplit.Below, 0.3, new RexLayout.Terminal("Build", ["make"], "/src"), "Studio", focus: false, CancellationToken.None);
        var browser = await client.NewBlockAsync(
            server.HostBlock, RexSplit.Left, 0.25, RexLayout.Block.FileBrowser(workingDirectory: "~"), "Studio", focus: true, CancellationToken.None);
        var local = await client.NewBlockAsync(
            server.HostBlock, RexSplit.Right, 0.5, RexLayout.Block.FileBrowser(), null, focus: false, CancellationToken.None);

        // Then
        await Verify(new { terminal, browser, local, runner.Invocations, server.Blocks });
    }

    [Test]
    public async Task GetBlockTypesAsync_And_RestartPluginAsync_Run_Rex()
    {
        // Given
        var (factory, server, runner) = ServiceProviderFixture.GetRequiredService<IRexClientFactory, FakeRexServer, FakeRexCliRunner>(
            services => services.AddFakeRexServer(fake => fake.AddPlugin("notes", "com.example.notes.page", "Notes", terminal: false)));
        await using var client = await factory.CreateAsync(forceCli: true, CancellationToken.None);

        // When
        var types = await client.GetBlockTypesAsync(CancellationToken.None);
        await client.RestartPluginAsync("notes", CancellationToken.None);

        // Then
        await Verify(new { types, runner.Invocations, server.RestartedPlugins });
    }
}
