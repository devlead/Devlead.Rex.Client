namespace Devlead.Rex.Client.Tests.Unit;

public class RexBlockMethodsTests
{
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task File_Browser_Methods_Go_To_A_Folder_Read_The_Selection_And_Rename_It(bool forceCli)
    {
        // Given
        var (factory, server) = ServiceProviderFixture.GetRequiredService<IRexClientFactory, FakeRexServer>();
        server.FileSystem.AddFile("~/work/report.csv", "name,qty\n");
        await using var rex = await factory.CreateAsync(forceCli, CancellationToken.None);
        var browser = (await rex.SplitAsync(
            server.HostBlock, RexSplit.Below, 0.3, RexLayout.Block.FileBrowser(), focus: false, CancellationToken.None)).BlockIds[0];

        // When
        await rex.GoToFolderAsync(browser, "~/work", CancellationToken.None);
        var selected = await rex.GetSelectedItemsAsync(browser, CancellationToken.None);
        await rex.RenameAsync(browser, "renamed.csv", null, CancellationToken.None);
        await rex.GoToFolderAsync(browser, "report.csv", CancellationToken.None);

        // Then
        await Assert.That(server.BrowserFolder(browser)).IsEqualTo("/home/rex/work");
        await Assert.That(selected).IsEquivalentTo([new RexFileItem("file", "report.csv", "/home/rex/work/report.csv", "text/csv", 9, FakeRexFileSystem.DefaultModifiedAt)]);
        await Assert.That(server.FileSystem.Get("~/work/report.csv")).IsNull();
        await Assert.That(server.FileSystem.Get("~/work/renamed.csv")?.Content).IsEqualTo("name,qty\n");
    }

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task Show_View_Switches_The_Viewer_And_Refuses_A_View_It_Has_Not(bool forceCli)
    {
        // Given
        var (factory, server) = ServiceProviderFixture.GetRequiredService<IRexClientFactory, FakeRexServer>();
        await using var rex = await factory.CreateAsync(forceCli, CancellationToken.None);
        var viewer = (await rex.SplitAsync(
            server.HostBlock, RexSplit.Below, 0.3, RexLayout.Block.FileViewer("~/report.csv"), focus: false, CancellationToken.None)).BlockIds[0];

        // When
        await rex.ShowViewAsync(viewer, RexViews.Hex, CancellationToken.None);
        Task Unknown() => rex.ShowViewAsync(viewer, "hologram", CancellationToken.None);

        // Then
        await Assert.That(Unknown).ThrowsException();
        await Assert.That(server.ViewerView(viewer)).IsEqualTo(RexViews.Hex);
    }

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task CallBlockMethodAsync_Returns_The_Result_And_Fails_On_A_Method_The_Block_Has_Not(bool forceCli)
    {
        // Given
        var (factory, server) = ServiceProviderFixture.GetRequiredService<IRexClientFactory, FakeRexServer>();
        server.FileSystem.AddDirectory("~/src");
        await using var rex = await factory.CreateAsync(forceCli, CancellationToken.None);
        var browser = (await rex.SplitAsync(
            server.HostBlock, RexSplit.Below, 0.3, RexLayout.Block.FileBrowser(), focus: false, CancellationToken.None)).BlockIds[0];

        // When
        var selected = await rex.CallBlockMethodAsync(browser, "selected", null, CancellationToken.None);
        var goTo = await rex.CallBlockMethodAsync(browser, "go_to", JsonElement.Parse("""{"path":"src"}"""), CancellationToken.None);
        Task Missing() => rex.CallBlockMethodAsync(browser, "show_view", JsonElement.Parse("""{"view":"hex"}"""), CancellationToken.None);
        Task NotAnObject() => rex.CallBlockMethodAsync(browser, "go_to", JsonElement.Parse("[]"), CancellationToken.None);

        // Then
        await Assert.That(selected.GetProperty("items")[0].GetProperty("path").GetString()).IsEqualTo("/home/rex/src");
        await Assert.That(goTo.ValueKind).IsEqualTo(JsonValueKind.Object);
        await Assert.That(server.BrowserFolder(browser)).IsEqualTo("/home/rex/src");
        await Assert.That(Missing).ThrowsException();
        await Assert.That(NotAnObject).Throws<ArgumentException>();
    }

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task CallBlockMethodAsync_Needs_Revision_57(bool forceCli)
    {
        // Given
        var (factory, server) = ServiceProviderFixture.GetRequiredService<IRexClientFactory, FakeRexServer>(
            services => services.AddFakeRexServer(fake => fake.ApiRevision = 41));
        await using var rex = await factory.CreateAsync(forceCli, CancellationToken.None);
        var before = server.Calls.Count;

        // When
        Task Call() => rex.CallBlockMethodAsync(server.HostBlock, "pwd", null, CancellationToken.None);

        // Then
        var error = await Assert.ThrowsAsync<RexUnsupportedException>(Call);
        await Assert.That(error!.Message).Contains("API revision 57");
        await Assert.That(server.Calls.Skip(before).Any(call => call.Method == BlockMethodRequest<JsonElement>.MethodName)).IsFalse();
    }

    [Test]
    public async Task GetKeymapAsync_Reads_Block_Type_Bindings_And_The_Keys_Of_Block_Actions()
    {
        // Given
        var (factory, server) = ServiceProviderFixture.GetRequiredService<IRexClientFactory, FakeRexServer>(
            services => services.AddFakeRexServer(fake => fake.ConfigDiagnostics.Add(new("warning", "nope isn't an action", "init.lua:7", Action: "nope"))));
        await using var rex = await factory.CreateAsync(forceCli: false, CancellationToken.None);

        // When
        var keymap = await rex.GetKeymapAsync(CancellationToken.None);

        // Then
        await Verify(new { keymap, Call = server.Calls[^1] });
    }

    [Test]
    public async Task GetKeymapAsync_Runs_Rex_Keymap_And_Reads_The_Same()
    {
        // Given
        var (factory, server, runner) = ServiceProviderFixture.GetRequiredService<IRexClientFactory, FakeRexServer, FakeRexCliRunner>();
        await using var api = await factory.CreateAsync(forceCli: false, CancellationToken.None);
        await using var cli = await factory.CreateAsync(forceCli: true, CancellationToken.None);

        // When
        var fromApi = await api.GetKeymapAsync(CancellationToken.None);
        var fromCli = await cli.GetKeymapAsync(CancellationToken.None);

        // Then
        await Assert.That(runner.Invocations[^1]).IsEquivalentTo(["keymap", "--json"]);
        await Assert.That(Describe(fromCli)).IsEqualTo(Describe(fromApi));
        await Assert.That(fromCli.Bindings[0].BlockType).IsEqualTo(RexFlavors.FileBrowser);
        await Assert.That(fromCli.Actions.Single(action => action.Name == "com.superlogical.fs.rename").Keys.Single().Key).IsEqualTo("r");

        static string Describe(RexKeymap keymap)
            => string.Join(
                '\n',
                keymap.Bindings.Select(binding => $"{string.Join(' ', binding.Keys)} {binding.Action} {binding.BlockType} {binding.Source}")
                    .Concat(keymap.Actions.Select(action => $"{action.Name} {string.Join(',', action.Keys.Select(key => key.Key))}"))
                    .Append($"{keymap.ConfigPath} {keymap.ConfigGeneration}"));
    }

    [Test]
    public async Task Older_Servers_Have_No_File_Browser_Methods_Or_Default_Keys()
    {
        // Given
        var (factory, server) = ServiceProviderFixture.GetRequiredService<IRexClientFactory, FakeRexServer>(
            services => services.AddFakeRexServer(fake => fake.ApiRevision = 64));
        await using var rex = await factory.CreateAsync(forceCli: false, CancellationToken.None);
        var browser = (await rex.SplitAsync(
            server.HostBlock, RexSplit.Below, 0.3, RexLayout.Block.FileBrowser(), focus: false, CancellationToken.None)).BlockIds[0];

        // When
        Task Selected() => rex.GetSelectedItemsAsync(browser, CancellationToken.None);
        var keymap = await rex.GetKeymapAsync(CancellationToken.None);

        // Then
        var error = await Assert.ThrowsAsync<RexApiException>(Selected);
        await Assert.That(error!.Code).IsEqualTo("method_not_found");
        await Assert.That(keymap.Actions).IsEmpty();
    }
}
