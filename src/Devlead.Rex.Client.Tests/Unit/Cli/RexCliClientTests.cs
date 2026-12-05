namespace Devlead.Rex.Client.Tests.Unit.Cli;

public class RexCliClientTests
{
    [Test]
    public async Task SplitAsync_Runs_Rex_Split()
    {
        // Given
        var (factory, server, runner) = ServiceProviderFixture.GetRequiredService<IRexClientFactory, FakeRexServer, FakeRexCliRunner>();
        await using var client = await factory.CreateAsync(forceCli: true, CancellationToken.None);

        // When
        var blockId = await client.SplitAsync(
            server.HostBlock, RexSplit.Above, 10, "Command", focus: false, "/work", ["myapp", "status"], CancellationToken.None);

        // Then
        await Verify(new { client.Transport, blockId, runner.Invocations, server.Calls, server.Blocks });
    }

    [Test]
    public async Task Methods_Without_A_Command_Go_Through_Rex_Api_Call()
    {
        // Given
        var (factory, server, runner) = ServiceProviderFixture.GetRequiredService<IRexClientFactory, FakeRexServer, FakeRexCliRunner>(
            services => services.AddFakeRexServer(fake => fake.AddBlock("Details", beside: fake.HostBlock, split: RexSplit.Below)));
        await using var client = await factory.CreateAsync(forceCli: true, CancellationToken.None);
        var details = server.Blocks[1].BlockId;

        // When
        await client.ResizeAsync(server.HostBlock, details, RexDirection.Vertical, 0.75, CancellationToken.None);
        await client.SetBlockLabelAsync(details, "Details - Hello Cake", CancellationToken.None);
        var blocks = await client.GetWindowBlocksAsync(server.HostBlock, CancellationToken.None);

        // Then
        await Verify(new { blocks, runner.Invocations, server.Calls });
    }

    [Test]
    public async Task CloseBlockAsync_Ignores_A_Block_Already_Gone()
    {
        // Given
        var (factory, server, runner) = ServiceProviderFixture.GetRequiredService<IRexClientFactory, FakeRexServer, FakeRexCliRunner>();
        await using var client = await factory.CreateAsync(forceCli: true, CancellationToken.None);

        // When
        await client.CloseBlockAsync("block:00000000-0000-0000-0000-000000000099", CancellationToken.None);

        // Then
        await Verify(new { runner.Invocations, server.Calls, server.Blocks });
    }

    [Test]
    public async Task Layout_And_Window_Methods_Go_Through_Rex_Api_Call()
    {
        // Given
        var (factory, server, runner) = ServiceProviderFixture.GetRequiredService<IRexClientFactory, FakeRexServer, FakeRexCliRunner>();
        await using var client = await factory.CreateAsync(forceCli: true, CancellationToken.None);

        // When
        var split = await client.SplitAsync(server.HostBlock, RexSplit.Below, 0.5, LayoutSamples.Panes, focus: false, CancellationToken.None);
        var window = await client.NewWindowAsync(server.HostBlock, "Tour", new RexLayout.Terminal("Shell", ["pwsh"]), focus: true, CancellationToken.None);
        await client.SetWindowLabelAsync(window.BlockIds[0], "Tour - Shell", CancellationToken.None);
        var zoomed = await client.ZoomBlockAsync(split.BlockIds[0], zoom: true, CancellationToken.None);
        await client.SwapBlocksAsync(split.BlockIds[1], split.BlockIds[2], CancellationToken.None);
        await client.FocusBlockAsync(server.HostBlock, CancellationToken.None);
        var layout = await client.GetWindowLayoutAsync(server.HostBlock, CancellationToken.None);
        await client.CloseWindowAsync(window.BlockIds[0], CancellationToken.None);
        await client.CloseWindowAsync(window.BlockIds[0], CancellationToken.None);
        var closed = await client.GetWindowLayoutAsync(window.BlockIds[0], CancellationToken.None);

        // Then
        await Verify(new { split, window, zoomed, layout, closed, runner.Invocations, server.Calls });
    }
}
