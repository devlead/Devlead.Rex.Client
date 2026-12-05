namespace Devlead.Rex.Client.Testing;

/// <remarks>
/// Each window keeps a real layout tree, so session.view reads back what was opened. Unlike Rex, splitting into a window
/// that has panes keeps the ratios it was given instead of evening them out.
/// </remarks>
public sealed partial class FakeRexServer
{
    private readonly List<FakeRexWindow> windows = [];
    private string? activeWindowId;
    private int lastWindow;
    private int lastSplit;

    private FakeRexWindow AddWindow(string label)
    {
        var window = new FakeRexWindow(NewId("window", ++lastWindow), label);
        windows.Add(window);
        activeWindowId ??= window.WindowId;
        return window;
    }

    /// <summary>Puts a restored pane beside a block, or beside everything in the window when <paramref name="anchorId"/> is null.</summary>
    private void PlaceRestored(FakeRexWindow window, string? anchorId, RexSplit side, string blockId)
    {
        var leaf = new FakeRexWindow.Leaf(blockId);
        if ((anchorId ?? window.Root?.Id) is { } anchor)
        {
            var newIsBefore = side is RexSplit.Left or RexSplit.Above;
            var direction = side is RexSplit.Left or RexSplit.Right ? RexDirection.Horizontal : RexDirection.Vertical;
            var split = new FakeRexWindow.Split(NewId("split", ++lastSplit), direction, 0.5, newIsBefore ? leaf : null, newIsBefore ? null : leaf);
            window.Insert(anchor, split, leaf);
        }
        else
        {
            window.Insert(null, null, leaf);
        }

        window.FocusedBlockId ??= blockId;
    }

    private JsonElement? NewSplit(NewSplitRequest request)
    {
        CheckSession(request.SessionId);
        var window = WindowHolding(request.AnchorId);
        CheckRatio(request.Ratio);

        List<string> blockIds = [];
        List<string> splitIds = [NewId("split", ++lastSplit)];
        var node = Open(request.Layout, window, blockIds, splitIds);
        var newIsBefore = request.Side == NewSplitRequest.Before;
        var split = new FakeRexWindow.Split(
            splitIds[0], request.Direction, request.Ratio, newIsBefore ? node : null, newIsBefore ? null : node);
        window.Insert(request.AnchorId, split, node);
        Focus(window, blockIds[0], request.Focus);

        return Write(new NewSplitResponse(blockIds, splitIds, request.AnchorId), RexJsonContext.Default.NewSplitResponse);
    }

    private JsonElement? NewWindow(NewWindowRequest request)
    {
        CheckSession(request.SessionId);
        var window = AddWindow(request.WindowLabel);
        List<string> blockIds = [];
        window.Insert(null, null, Open(request.Layout, window, blockIds, []));
        window.FocusedBlockId = blockIds[0];
        if (request.Focus)
        {
            activeWindowId = window.WindowId;
        }

        return Write(new NewWindowResponse(window.WindowId, blockIds), RexJsonContext.Default.NewWindowResponse);
    }

    /// <summary>Opens the blocks and splits of a layout, numbering them in layout order, splits before their parts.</summary>
    private FakeRexWindow.Node Open(LayoutNode layout, FakeRexWindow window, List<string> blockIds, List<string> splitIds)
    {
        switch (layout)
        {
            case { Block: { } block, Split: null }:
                var opened = new FakeRexBlock(
                    NewId("block", ++lastBlock), window.WindowId, block.Label, block.Options.Command, block.Options.Cwd, Owned: true);
                blocks.Add(opened);
                blockIds.Add(opened.BlockId);
                return new FakeRexWindow.Leaf(opened.BlockId);

            case { Split: { } split, Block: null }:
                CheckRatio(split.Ratio);
                var splitId = NewId("split", ++lastSplit);
                splitIds.Add(splitId);
                var before = Open(split.Before, window, blockIds, splitIds);
                var after = Open(split.After, window, blockIds, splitIds);
                return new FakeRexWindow.Split(splitId, split.Direction, split.Ratio, before, after);

            default:
                throw FakeRexException.BadRequest("a layout node needs either a block or a split");
        }
    }

    private JsonElement? View(SessionViewRequest request)
    {
        CheckSession(request.SessionId);
        return Write(
            new SessionViewResponse(
                [.. windows.Select(window => new SessionViewResponse.Window(
                    window.WindowId,
                    [
                        new(
                            [.. window.BlockIds.Select(blockId => new SessionViewResponse.ViewBlock(blockId, blocks[Find(blockId)].Label))],
                            SessionViewResponse.Layer.Tiled,
                            window.Root is { } root ? ViewOf(root, 0, 0, 1, 1) : null),
                    ],
                    window.Label,
                    window.FocusedBlockId,
                    window.ZoomedBlockId))],
                activeWindowId),
            RexJsonContext.Default.SessionViewResponse);
    }

    private static SessionViewResponse.ViewNode ViewOf(FakeRexWindow.Node node, double x, double y, double width, double height)
    {
        IReadOnlyList<double> rect = [Round(x), Round(y), Round(width), Round(height)];
        if (node is FakeRexWindow.Split split)
        {
            var (before, after) = split.Direction == RexDirection.Horizontal
                ? (ViewOf(split.Before!, x, y, width * split.Ratio, height), ViewOf(split.After!, x + (width * split.Ratio), y, width * (1 - split.Ratio), height))
                : (ViewOf(split.Before!, x, y, width, height * split.Ratio), ViewOf(split.After!, x, y + (height * split.Ratio), width, height * (1 - split.Ratio)));
            return new(rect, Split: new(split.Id, split.Direction, split.Ratio, before, after));
        }

        return new(rect, BlockId: node.Id);

        static double Round(double value) => Math.Round(value, 6);
    }

    /// <summary>Moves the innermost split in the direction that has one block before it and the other after it, as Rex does.</summary>
    private JsonElement? Resize(ResizePaneRequest request)
    {
        CheckSession(request.SessionId);
        CheckRatio(request.Ratio);
        var window = WindowHolding(request.BeforeBlockId);
        var before = window.Find(request.BeforeBlockId)!;
        var after = window.Find(request.AfterBlockId) ?? throw FakeRexException.BadRequest($"{request.AfterBlockId} isn't in the same window");

        var split = window.AncestorsOf(before)
            .FirstOrDefault(split => split.Direction == request.Direction && split.Before!.Holds(before) && split.After!.Holds(after))
            ?? throw FakeRexException.BadRequest($"no {request.Direction} split has {request.BeforeBlockId} before it and {request.AfterBlockId} after it");
        split.Ratio = request.Ratio;
        return null;
    }

    private JsonElement? Swap(SwapBlocksRequest request)
    {
        CheckSession(request.SessionId);
        var (window, otherWindow) = (WindowHolding(request.BlockId), WindowHolding(request.OtherBlockId));
        var (leaf, other) = ((FakeRexWindow.Leaf)window.Find(request.BlockId)!, (FakeRexWindow.Leaf)otherWindow.Find(request.OtherBlockId)!);
        (leaf.BlockId, other.BlockId) = (other.BlockId, leaf.BlockId);

        var (index, otherIndex) = (Find(request.BlockId), Find(request.OtherBlockId));
        blocks[index] = blocks[index] with { WindowId = otherWindow.WindowId };
        blocks[otherIndex] = blocks[otherIndex] with { WindowId = window.WindowId };
        return null;
    }

    private JsonElement? Zoom(ZoomBlockRequest request)
    {
        CheckSession(request.SessionId);
        var window = WindowHolding(request.BlockId);
        var zoomed = request.Zoom ?? window.ZoomedBlockId != request.BlockId;
        window.ZoomedBlockId = zoomed ? request.BlockId : window.ZoomedBlockId == request.BlockId ? null : window.ZoomedBlockId;
        return Write(new ZoomBlockResponse(request.BlockId, zoomed), RexJsonContext.Default.ZoomBlockResponse);
    }

    private JsonElement? FocusBlock(FocusBlockRequest request)
    {
        CheckSession(request.SessionId);
        Focus(WindowHolding(request.BlockId), request.BlockId, focus: true);
        return null;
    }

    private JsonElement? SetWindowLabel(SetWindowLabelRequest request)
    {
        CheckSession(request.SessionId);
        FindWindow(request.WindowId).Label = request.Label;
        return null;
    }

    private JsonElement? CloseWindow(CloseWindowRequest request)
    {
        CheckSession(request.SessionId);
        var window = FindWindow(request.WindowId);
        blocks.RemoveAll(block => block.WindowId == window.WindowId);
        RemoveWindow(window);
        return null;
    }

    /// <summary>Takes a closed pane out of its window's tree, and closes the window with its last pane, as Rex does.</summary>
    private void RemoveFromLayout(string blockId)
    {
        if (windows.Find(window => window.Find(blockId) is not null) is { } window)
        {
            window.Remove(blockId);
            if (window.Root is null)
            {
                RemoveWindow(window);
            }
        }
    }

    private void RemoveWindow(FakeRexWindow window)
    {
        windows.Remove(window);
        if (activeWindowId == window.WindowId)
        {
            activeWindowId = windows.FirstOrDefault()?.WindowId;
        }
    }

    private void Focus(FakeRexWindow window, string blockId, bool focus)
    {
        if (focus)
        {
            window.FocusedBlockId = blockId;
            activeWindowId = window.WindowId;
        }
    }

    private FakeRexWindow WindowHolding(string id)
        => windows.Find(window => window.Find(id) is not null) ?? throw FakeRexException.NotFound(id.StartsWith("split:", StringComparison.Ordinal) ? "split" : "block", id);

    private FakeRexWindow FindWindow(string windowId)
        => windows.Find(window => window.WindowId == windowId) ?? throw FakeRexException.NotFound("window", windowId);

    private static void CheckRatio(double ratio)
    {
        if (ratio is not (> 0 and < 1))
        {
            throw FakeRexException.BadRequest(string.Create(CultureInfo.InvariantCulture, $"ratio {ratio} isn't between 0 and 1"));
        }
    }
}
