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

    private static async Task SkipBefore57Async(IRexClient rex, CancellationToken cancellationToken)
    {
        if (!await rex.SupportsAsync(RexApiFeature.BlockTypes, cancellationToken))
        {
            Skip.Test("The Rex server is older than 1.1.0-preview.1 (API revision 57).");
        }
    }
}
