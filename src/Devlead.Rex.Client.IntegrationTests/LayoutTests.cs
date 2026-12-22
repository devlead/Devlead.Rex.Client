namespace Devlead.Rex.Client.IntegrationTests;

[RequiresRex]
[NotInParallel(nameof(LayoutTests))]
public class LayoutTests
{
    // Panes that print and stay open, with a program every machine running these tests has.
    private static readonly RexTerminalOptions KeepOpen = new() { KeepOpen = true };

    // A pane closes when its command ends, and this split has no keep-open option, so it runs a shell that waits for input:
    // one the server's machine has, which for an isolated server is Linux or macOS whatever this machine runs.
    private static readonly string[] WaitingShell = OperatingSystem.IsWindows() && !LiveRex.Isolated ? ["cmd", "/k"] : ["sh"];

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task Window_Opens_From_A_Layout_And_Its_Panes_Can_Be_Relabelled_Zoomed_Swapped_And_Closed(bool forceCli, CancellationToken cancellationToken)
    {
        // Given
        await using var rex = await LiveRex.Get<IRexClientFactory>().CreateAsync(forceCli, cancellationToken);
        var label = LiveRex.UniqueLabel("it-window");
        var layout = new RexLayout.Split(
            RexDirection.Vertical,
            0.3,
            new RexLayout.Terminal("One", ["dotnet", "--version"], Options: KeepOpen),
            new RexLayout.Split(
                RexDirection.Horizontal,
                0.5,
                new RexLayout.Terminal("Two", ["dotnet", "--version"], Options: KeepOpen),
                new RexLayout.Terminal("Three", ["dotnet", "--version"], Options: KeepOpen)));

        // When
        var window = await rex.NewWindowAsync(LiveRex.Block, label, layout, focus: false, cancellationToken);
        RexWindowLayout? opened, changed;
        bool zoomed;
        try
        {
            opened = await rex.GetWindowLayoutAsync(window.BlockIds[0], cancellationToken);

            await rex.SetWindowLabelAsync(window.BlockIds[0], label + "-renamed", cancellationToken);
            await rex.SetBlockLabelAsync(window.BlockIds[0], "Renamed", cancellationToken);
            await rex.FocusBlockAsync(window.BlockIds[1], cancellationToken);
            zoomed = await rex.ZoomBlockAsync(window.BlockIds[1], zoom: true, cancellationToken);
            await rex.ZoomBlockAsync(window.BlockIds[1], zoom: false, cancellationToken);
            await rex.SwapBlocksAsync(window.BlockIds[1], window.BlockIds[2], cancellationToken);
            changed = await rex.GetWindowLayoutAsync(window.BlockIds[0], cancellationToken);
        }
        finally
        {
            await rex.CloseWindowAsync(window.BlockIds[0], CancellationToken.None);
            await rex.FocusBlockAsync(LiveRex.Block, CancellationToken.None);
        }

        var closed = await LiveRex.EventuallyAsync(async () => await rex.GetWindowLayoutAsync(window.BlockIds[0], cancellationToken) is null);

        // Then
        await Assert.That(window.BlockIds).Count().IsEqualTo(3);
        await Assert.That(opened).IsNotNull();
        await Assert.That(opened!.WindowId).IsEqualTo(window.WindowId);
        await Assert.That(opened.Label).IsEqualTo(label);
        await Assert.That(opened.Blocks.Select(block => block.Label)).IsEquivalentTo(["One", "Two", "Three"]);
        await Assert.That(opened.Root).IsTypeOf<RexLayoutNode.Split>();
        await Assert.That(zoomed).IsTrue();
        await Assert.That(changed).IsNotNull();
        await Assert.That(changed!.Label).IsEqualTo(label + "-renamed");
        await Assert.That(changed.Blocks.Select(block => block.Label)).Contains("Renamed");
        await Assert.That(changed.ZoomedBlock).IsNull();
        await Assert.That(OrderOf(changed.Root)).IsEquivalentTo([window.BlockIds[0], window.BlockIds[2], window.BlockIds[1]], TUnit.Assertions.Enums.CollectionOrdering.Matching);
        await Assert.That(closed).IsTrue();
    }

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task Split_Opens_A_Pane_Beside_This_One_And_Closes_It(bool forceCli, CancellationToken cancellationToken)
    {
        // Given
        await using var rex = await LiveRex.Get<IRexClientFactory>().CreateAsync(forceCli, cancellationToken);
        var label = LiveRex.UniqueLabel("it-split");

        // When
        var opened = await rex.SplitAsync(
            LiveRex.Block, RexSplit.Below, 20, label, focus: false, Environment.CurrentDirectory, WaitingShell, cancellationToken);
        IReadOnlyList<RexBlock> blocks;
        try
        {
            blocks = await rex.GetWindowBlocksAsync(LiveRex.Block, cancellationToken);
        }
        finally
        {
            await rex.CloseBlockAsync(opened, CancellationToken.None);
        }

        var closed = await LiveRex.EventuallyAsync(async ()
            => (await rex.GetWindowBlocksAsync(LiveRex.Block, cancellationToken)).All(block => block.BlockId != opened));

        // Then
        await Assert.That(blocks.Select(block => (block.BlockId, block.Label))).Contains((opened, label));
        await Assert.That(closed).IsTrue();
    }

    private static List<string> OrderOf(RexLayoutNode? node)
        => node switch
        {
            RexLayoutNode.Block block => [block.BlockId],
            RexLayoutNode.Split split => [.. OrderOf(split.Before), .. OrderOf(split.After)],
            _ => [],
        };
}
