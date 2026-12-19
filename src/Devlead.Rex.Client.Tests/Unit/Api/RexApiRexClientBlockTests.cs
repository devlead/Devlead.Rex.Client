namespace Devlead.Rex.Client.Tests.Unit.Api;

public class RexApiRexClientBlockTests
{
    [Test]
    public async Task NewBlockAsync_Runs_A_Terminal_On_Another_Host_In_This_Session()
    {
        // Given
        var (factory, server) = ServiceProviderFixture.GetRequiredService<IRexClientFactory, FakeRexServer>(
            services => services.AddFakeRexServer(fake => fake.AddHost("Studio", "studio.example.ts.net")));
        await using var client = await factory.CreateAsync(forceCli: false, CancellationToken.None);

        // When
        var blockId = await client.NewBlockAsync(
            server.HostBlock, RexSplit.Below, 0.3, new RexLayout.Terminal("Build", ["make"], "/src"), "studio", focus: true, CancellationToken.None);
        var layout = await client.GetWindowLayoutAsync(blockId, CancellationToken.None);

        // Then
        await Verify(new { blockId, layout, server.Calls, server.Blocks });
    }

    [Test]
    public async Task NewBlockAsync_On_Another_Host_Needs_Revision_57_And_Sends_Nothing_Before()
    {
        // Given
        var (factory, server) = ServiceProviderFixture.GetRequiredService<IRexClientFactory, FakeRexServer>(
            services => services.AddFakeRexServer(fake =>
            {
                fake.ApiRevision = 41;
                fake.AddHost("Studio", "studio.example.ts.net");
            }));
        await using var client = await factory.CreateAsync(forceCli: false, CancellationToken.None);

        // When
        Task NewBlock() => client.NewBlockAsync(
            server.HostBlock, RexSplit.Right, 0.5, new RexLayout.Terminal("Build", ["make"]), "Studio", focus: false, CancellationToken.None);

        // Then
        await ThrowsTask(NewBlock).IgnoreStackTrace().AppendValue("calls", server.Calls);
    }

    [Test]
    public async Task NewBlockAsync_Names_The_Hosts_When_One_Is_Unknown_And_Refuses_A_Split()
    {
        // Given
        var (factory, server) = ServiceProviderFixture.GetRequiredService<IRexClientFactory, FakeRexServer>(
            services => services.AddFakeRexServer(fake => fake.AddHost("Studio", "studio.example.ts.net")));
        await using var client = await factory.CreateAsync(forceCli: false, CancellationToken.None);
        var terminal = new RexLayout.Terminal("Build", ["make"]);

        // When
        Task UnknownHost() => client.NewBlockAsync(server.HostBlock, RexSplit.Right, 0.5, terminal, "Nowhere", focus: false, CancellationToken.None);
        Task Split() => client.NewBlockAsync(
            server.HostBlock, RexSplit.Right, 0.5, new RexLayout.Split(RexDirection.Horizontal, 0.5, terminal, terminal), null, focus: false, CancellationToken.None);

        // Then
        await Verify(new
        {
            UnknownHost = (await Assert.ThrowsAsync<ArgumentException>(UnknownHost))!.Message,
            Split = (await Assert.ThrowsAsync<ArgumentException>(Split))!.Message,
            server.Blocks,
        });
    }

    [Test]
    public async Task SplitAsync_Opens_A_File_Browser_Whose_Terminal_Capture_And_Input_Reach()
    {
        // Given
        var (factory, server) = ServiceProviderFixture.GetRequiredService<IRexClientFactory, FakeRexServer>();
        await using var client = await factory.CreateAsync(forceCli: false, CancellationToken.None);

        // When
        var opened = await client.SplitAsync(
            server.HostBlock, RexSplit.Left, 0.25, RexLayout.Block.FileBrowser(workingDirectory: "~/src"), focus: false, CancellationToken.None);
        var browser = opened.BlockIds[0];
        server.SetTerminalText(browser, "~/src\n  Devlead.Rex.Client\n");
        await client.SendInputAsync(browser, [new RexInput.Key("down")], CancellationToken.None);
        var text = await client.CaptureAsync(browser, null, CancellationToken.None);
        var blocks = await client.GetWindowBlocksAsync(browser, CancellationToken.None);

        // Then
        await Verify(new { text, blocks, server.Calls });
    }

    [Test]
    public async Task Full_Names_Of_Terminal_Methods_Reach_Only_Shells()
    {
        // Given: what this client sends before revision 57
        await using var server = new FakeRexServer();
        var browser = server.Invoke(RexLayoutWire.NewSplit(
            server.SessionId, server.HostBlock, RexSplit.Right, 0.5, RexLayout.Block.FileBrowser(), focus: false)).BlockIds[0];

        // When
        void Capture() => server.Invoke(TerminalFormatRequest.From(server.SessionId, browser, new RexCapture()));

        // Then
        var error = Assert.Throws<FakeRexException>(Capture);
        await Verify(new { error!.Code, error.Message });
    }

    [Test]
    public async Task GetBlockTypesAsync_Lists_Flavors_And_RestartPluginAsync_Brings_A_Crashed_Plugin_Back()
    {
        // Given
        var (factory, server) = ServiceProviderFixture.GetRequiredService<IRexClientFactory, FakeRexServer>(
            services => services.AddFakeRexServer(fake =>
            {
                fake.AddPlugin("notes", "com.example.notes.page", "Notes");
                fake.CrashPlugin("notes");
            }));
        await using var client = await factory.CreateAsync(forceCli: false, CancellationToken.None);

        // When
        var crashed = await client.GetBlockTypesAsync(CancellationToken.None);
        var crashedStatus = (await client.GetServerStatusAsync(CancellationToken.None)).Plugins;
        await client.RestartPluginAsync("notes", CancellationToken.None);
        var restarted = (await client.GetBlockTypesAsync(CancellationToken.None)).Single(type => type.Creator == "notes");
        var restartedStatus = (await client.GetServerStatusAsync(CancellationToken.None)).Plugins;

        // Then
        await Verify(new { crashed, crashedStatus, restarted, restartedStatus, server.RestartedPlugins });
    }

    [Test]
    public async Task GetBlockTypesAsync_And_RestartPluginAsync_Need_Revision_57()
    {
        // Given
        var (factory, server) = ServiceProviderFixture.GetRequiredService<IRexClientFactory, FakeRexServer>(
            services => services.AddFakeRexServer(fake => fake.ApiRevision = 41));
        await using var client = await factory.CreateAsync(forceCli: false, CancellationToken.None);

        // When
        Task Types() => client.GetBlockTypesAsync(CancellationToken.None);
        Task Restart() => client.RestartPluginAsync("notes", CancellationToken.None);

        // Then
        await Verify(new
        {
            Types = (await Assert.ThrowsAsync<RexUnsupportedException>(Types))!.Message,
            Restart = (await Assert.ThrowsAsync<RexUnsupportedException>(Restart))!.Message,
            server.Calls,
        });
    }
}
