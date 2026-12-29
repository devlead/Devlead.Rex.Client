namespace Devlead.Rex.Client.IntegrationTests;

/// <summary>
/// What Rex 1.1.0-preview.1 (API revision 57) added: block types, blocks of any flavor such as the file browser, their
/// terminals, the server's plugins, and blocks on other hosts. Skipped on an older server.
/// </summary>
[RequiresRex]
[NotInParallel(nameof(LayoutTests))]
public class PluginBlockTests
{
    /// <summary>A host label or ID from rex hosts that the remote-block test runs a terminal on. Unset skips it.</summary>
    private const string HostVariable = "REX_TEST_HOST";

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task Block_Types_And_Status_List_The_File_Browser_And_Plugins(bool forceCli, CancellationToken cancellationToken)
    {
        // Given
        await using var rex = await LiveRex.Get<IRexClientFactory>().CreateAsync(forceCli, cancellationToken);
        await SkipBefore57Async(rex, cancellationToken);

        // When
        var types = await rex.GetBlockTypesAsync(cancellationToken);
        var status = await rex.GetServerStatusAsync(cancellationToken);

        // Then
        var browser = types.SingleOrDefault(type => type.Flavor == RexFlavors.FileBrowser);
        await Assert.That(browser).IsNotNull();
        await Assert.That(browser!.HasTerminal).IsTrue();
        await Assert.That(types.Single(type => type.Flavor == RexFlavors.Shell).HasTerminal).IsTrue();
        await Assert.That(status.ApiRevision).IsGreaterThanOrEqualTo(57);
        await Assert.That(status.Plugins).IsNotNull();
        await Assert.That(status.NetworkPlugins).IsNotNull();
        // Rex 1.1.0-preview.4 lists each block type's default keys. An older rex CLI drops them, whatever the server sends.
        if (status.ApiRevision >= 69 && (!forceCli || await CliApiRevisionAsync(cancellationToken) >= 69))
        {
            await Assert.That(browser.Keys.Any(key => key.Action == "rename")).IsTrue();
        }
    }

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task A_File_Browser_Opens_Beside_This_Pane_And_Its_Terminal_Can_Be_Captured(bool forceCli, CancellationToken cancellationToken)
    {
        // Given
        await using var rex = await LiveRex.Get<IRexClientFactory>().CreateAsync(forceCli, cancellationToken);
        await SkipBefore57Async(rex, cancellationToken);
        var label = LiveRex.UniqueLabel("it-files");

        // When
        var result = await rex.SplitAsync(
            LiveRex.Block, RexSplit.Below, 0.3, RexLayout.Block.FileBrowser(label, "~"), focus: false, cancellationToken);
        var browser = result.BlockIds[0];
        var text = string.Empty;
        IReadOnlyList<RexBlock> blocks;
        try
        {
            // Without a Rex app attached, the browser draws only once something touches it, so press a key that moves its cursor.
            await rex.SendInputAsync(browser, [new RexInput.Key("down")], cancellationToken);
            await LiveRex.EventuallyAsync(async () => (text = await rex.CaptureAsync(browser, null, cancellationToken)).Trim().Length > 0);
            blocks = await rex.GetWindowBlocksAsync(LiveRex.Block, cancellationToken);
        }
        finally
        {
            await rex.CloseBlockAsync(browser, CancellationToken.None);
            await rex.FocusBlockAsync(LiveRex.Block, CancellationToken.None);
        }

        // Then
        await Assert.That(text.Trim()).IsNotEmpty();
        var listed = blocks.SingleOrDefault(block => block.BlockId == browser);
        await Assert.That(listed).IsNotNull();
        await Assert.That(listed!.Label).IsEqualTo(label);
        await Assert.That(listed.Flavor).IsEqualTo(RexFlavors.FileBrowser);
    }

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task A_Terminal_Runs_On_Another_Host_In_This_Session(bool forceCli, CancellationToken cancellationToken)
    {
        // Given
        if (Environment.GetEnvironmentVariable(HostVariable) is not { Length: > 0 } host)
        {
            Skip.Test($"Set {HostVariable} to a host from rex hosts to run a block there.");
            return;
        }

        await using var rex = await LiveRex.Get<IRexClientFactory>().CreateAsync(forceCli, cancellationToken);
        await SkipBefore57Async(rex, cancellationToken);
        var label = LiveRex.UniqueLabel("it-remote");

        // When: sh, as the host is most likely Linux or macOS whatever this machine runs
        var blockId = await rex.NewBlockAsync(
            LiveRex.Block, RexSplit.Below, 0.3, new RexLayout.Terminal(label, ["sh"], Options: new() { KeepOpen = true }), host, focus: false, cancellationToken);
        IReadOnlyList<RexBlock> blocks;
        try
        {
            blocks = await rex.GetWindowBlocksAsync(LiveRex.Block, cancellationToken);
        }
        finally
        {
            await rex.CloseBlockAsync(blockId, CancellationToken.None);
            await rex.FocusBlockAsync(LiveRex.Block, CancellationToken.None);
        }

        // Then
        var listed = blocks.SingleOrDefault(block => block.BlockId == blockId);
        await Assert.That(listed).IsNotNull();
        await Assert.That(listed!.Label).IsEqualTo(label);
        await Assert.That(listed.Host).IsNotNull();
    }

    [Test]
    [SharesMachineWithRex]
    [Arguments(false)]
    [Arguments(true)]
    public async Task A_Csv_Opens_In_The_File_Viewer_As_A_Table(bool forceCli, CancellationToken cancellationToken)
    {
        // Given
        await using var rex = await LiveRex.Get<IRexClientFactory>().CreateAsync(forceCli, cancellationToken);
        if (!await rex.SupportsAsync(RexApiFeature.OpenItems, cancellationToken))
        {
            Skip.Test("The Rex server is older than 1.1.0-preview.2 (API revision 64).");
            return;
        }

        var folder = Directory.CreateTempSubdirectory("rex-it-open-");
        var csv = Path.Combine(folder.FullName, "report.csv");
        await File.WriteAllTextAsync(csv, "name,qty\nalpha,1\nbeta,22\n", cancellationToken);

        // When: the server picks the viewer, which claims every type, as nothing else claims text/csv
        var opened = await rex.OpenItemsAsync(LiveRex.Block, [csv], new RexOpenOptions(Side: RexSplit.Below), cancellationToken);
        var text = string.Empty;
        try
        {
            // The viewer draws once something touches it, so press a key that only moves its cursor.
            await rex.SendInputAsync(opened.BlockId, [new RexInput.Key("down")], cancellationToken);
            await LiveRex.EventuallyAsync(async () => (text = await rex.CaptureAsync(opened.BlockId, null, cancellationToken)).Contains("alpha", StringComparison.Ordinal));
        }
        finally
        {
            await rex.CloseBlockAsync(opened.BlockId, CancellationToken.None);
            await rex.FocusBlockAsync(LiveRex.Block, CancellationToken.None);
            folder.Delete(recursive: true);
        }

        // Then
        await Assert.That(opened.Flavor).IsEqualTo(RexFlavors.FileViewer);
        await Assert.That(opened.MediaType).IsEqualTo("text/csv");
        await Assert.That(text).Contains("report.csv");
        await Assert.That(text).Contains("beta");
    }

    private static async Task SkipBefore57Async(IRexClient rex, CancellationToken cancellationToken)
    {
        if (!await rex.SupportsAsync(RexApiFeature.BlockTypes, cancellationToken))
        {
            Skip.Test("The Rex server is older than 1.1.0-preview.1 (API revision 57).");
        }
    }

    /// <summary>The API revision of the rex CLI itself, which can be older than the server's.</summary>
    private static async Task<int> CliApiRevisionAsync(CancellationToken cancellationToken)
    {
        var json = await LiveRex.Get<Devlead.Rex.Client.Cli.IRexCliRunner>().RunAsync(["version", "--json"], cancellationToken);
        using var document = System.Text.Json.JsonDocument.Parse(json);
        return document.RootElement.TryGetProperty("api_revision", out var revision) && revision.TryGetInt32(out var value) ? value : 0;
    }
}
