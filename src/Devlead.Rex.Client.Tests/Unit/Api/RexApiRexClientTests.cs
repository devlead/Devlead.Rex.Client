namespace Devlead.Rex.Client.Tests.Unit.Api;

public class RexApiRexClientTests
{
    [Test]
    public async Task SplitAsync_Opens_A_Pane_And_Gives_It_Up()
    {
        // Given
        var (factory, server) = ServiceProviderFixture.GetRequiredService<IRexClientFactory, FakeRexServer>();
        await using var client = await factory.CreateAsync(forceCli: false, CancellationToken.None);

        // When
        var blockId = await client.SplitAsync(
            server.HostBlock, RexSplit.Left, 30, "Info", focus: false, "/work", ["myapp", "info"], CancellationToken.None);

        // Then
        await Verify(new { client.Transport, blockId, server.Calls, server.Blocks });
    }

    [Test]
    public async Task ResizeAsync_And_SetBlockLabelAsync_Use_The_Session()
    {
        // Given
        var (factory, server) = ServiceProviderFixture.GetRequiredService<IRexClientFactory, FakeRexServer>(
            services => services.AddFakeRexServer(fake => fake.AddBlock("Menu")));
        await using var client = await factory.CreateAsync(forceCli: false, CancellationToken.None);
        var menu = server.Blocks[1].BlockId;

        // When
        await client.ResizeAsync(server.HostBlock, menu, RexDirection.Horizontal, 0.7, CancellationToken.None);
        await client.SetBlockLabelAsync(menu, "Menu - Tour", CancellationToken.None);

        // Then
        await Verify(new { server.Calls, server.Blocks });
    }

    [Test]
    public async Task GetWindowBlocksAsync_Lists_The_Window()
    {
        // Given
        var (factory, server) = ServiceProviderFixture.GetRequiredService<IRexClientFactory, FakeRexServer>(
            services => services.AddFakeRexServer(fake =>
            {
                fake.AddBlock("Info - hello.cs");
                fake.AddBlock("Menu - Tour");
            }));
        await using var client = await factory.CreateAsync(forceCli: false, CancellationToken.None);

        // When
        var blocks = await client.GetWindowBlocksAsync(server.HostBlock, CancellationToken.None);

        // Then
        await Verify(blocks);
    }

    [Test]
    public async Task CloseBlockAsync_Ignores_A_Block_Already_Gone()
    {
        // Given
        var (factory, server) = ServiceProviderFixture.GetRequiredService<IRexClientFactory, FakeRexServer>();
        await using var client = await factory.CreateAsync(forceCli: false, CancellationToken.None);
        var blockId = await client.SplitAsync(
            server.HostBlock, RexSplit.Right, 20, "Menu", focus: true, "/work", ["myapp", "menu"], CancellationToken.None);

        // When
        await client.CloseBlockAsync(blockId, CancellationToken.None);
        await client.CloseBlockAsync(blockId, CancellationToken.None);

        // Then
        await Verify(new { server.Calls, server.Blocks });
    }

    [Test]
    public async Task SplitAsync_Opens_A_Layout_In_One_Call_And_Reads_It_Back()
    {
        // Given
        var (factory, server) = ServiceProviderFixture.GetRequiredService<IRexClientFactory, FakeRexServer>();
        await using var client = await factory.CreateAsync(forceCli: false, CancellationToken.None);

        // When
        var result = await client.SplitAsync(server.HostBlock, RexSplit.Right, 0.7, LayoutSamples.Panes, focus: true, CancellationToken.None);
        var layout = await client.GetWindowLayoutAsync(server.HostBlock, CancellationToken.None);

        // Then
        await Verify(new { result, layout, server.Calls });
    }

    [Test]
    public async Task Window_Methods_Open_Label_Zoom_Swap_Focus_And_Close_A_Tab()
    {
        // Given
        var (factory, server) = ServiceProviderFixture.GetRequiredService<IRexClientFactory, FakeRexServer>();
        await using var client = await factory.CreateAsync(forceCli: false, CancellationToken.None);

        // When
        var window = await client.NewWindowAsync(server.HostBlock, "Tour", LayoutSamples.Panes, focus: false, CancellationToken.None);
        var (status, menu) = (window.BlockIds[0], window.BlockIds[1]);
        await client.SetWindowLabelAsync(menu, "Tour - More", CancellationToken.None);
        bool[] zoomed =
        [
            await client.ZoomBlockAsync(menu, zoom: null, CancellationToken.None),
            await client.ZoomBlockAsync(menu, zoom: true, CancellationToken.None),
        ];
        await client.SwapBlocksAsync(status, menu, CancellationToken.None);
        await client.FocusBlockAsync(status, CancellationToken.None);
        var opened = await client.GetWindowLayoutAsync(status, CancellationToken.None);
        await client.CloseWindowAsync(status, CancellationToken.None);
        await client.CloseWindowAsync(status, CancellationToken.None);
        var closed = await client.GetWindowLayoutAsync(status, CancellationToken.None);

        // Then
        await Verify(new { window, zoomed, opened, closed, server.Calls, server.Blocks });
    }

    [Test]
    public async Task ResizeAsync_Moves_The_Split_The_Layout_Reads_Back()
    {
        // Given
        var (factory, server) = ServiceProviderFixture.GetRequiredService<IRexClientFactory, FakeRexServer>();
        await using var client = await factory.CreateAsync(forceCli: false, CancellationToken.None);
        var result = await client.SplitAsync(server.HostBlock, RexSplit.Right, 0.7, LayoutSamples.Panes, focus: false, CancellationToken.None);

        // When
        await client.ResizeAsync(server.HostBlock, result.BlockIds[2], RexDirection.Horizontal, 0.4, CancellationToken.None);
        await client.ResizeAsync(result.BlockIds[1], result.BlockIds[2], RexDirection.Horizontal, 0.5, CancellationToken.None);
        var layout = await client.GetWindowLayoutAsync(server.HostBlock, CancellationToken.None);

        // Then
        await Assert.That(layout?.Root).IsTypeOf<RexLayoutNode.Split>();
        var root = (RexLayoutNode.Split)layout!.Root!;
        var panes = (RexLayoutNode.Split)((RexLayoutNode.Split)root.After).After;
        await Assert.That(root.Ratio).IsEqualTo(0.4);
        await Assert.That(panes.Ratio).IsEqualTo(0.5);
    }
}
