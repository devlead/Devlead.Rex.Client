namespace Devlead.Rex.Client.Api.Protocol;

/// <summary>
/// Turns <see cref="RexLayout"/> into the layout tree session.new_split and session.new_window take, and session.view's
/// windows into <see cref="RexWindowLayout"/>. Every transport and the fakes share it, so they send the same requests.
/// </summary>
internal static class RexLayoutWire
{
    /// <summary>A new key for each call, so a retry of that one call opens its layout once.</summary>
    public static string NewIdempotencyKey() => Guid.NewGuid().ToString();

    /// <param name="sessionId">The session, or null when rex api call -s names it.</param>
    /// <param name="anchorBlock">The block to split.</param>
    /// <param name="split">Where the layout goes.</param>
    /// <param name="ratio">The layout's share of the anchor's space.</param>
    /// <param name="layout">What to open.</param>
    /// <param name="focus">Whether the new block takes focus.</param>
    public static NewSplitRequest NewSplit(string? sessionId, string anchorBlock, RexSplit split, double ratio, RexLayout layout, bool focus)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(ratio);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(ratio, 1);

        // The request's ratio is always the share of the before (left or top) part, rounded so 1 - 0.7 is 0.3.
        var newIsBefore = split is RexSplit.Left or RexSplit.Above;
        return new NewSplitRequest(
            sessionId,
            anchorBlock,
            split is RexSplit.Left or RexSplit.Right ? RexDirection.Horizontal : RexDirection.Vertical,
            newIsBefore ? NewSplitRequest.Before : NewSplitRequest.After,
            newIsBefore ? ratio : Math.Round(1 - ratio, 10),
            focus,
            ToNode(layout),
            NewIdempotencyKey());
    }

    public static NewWindowRequest NewWindow(string? sessionId, string label, RexLayout layout, bool focus)
        => new(sessionId, label, focus, ToNode(layout), NewIdempotencyKey());

    public static LayoutNode ToNode(RexLayout layout)
        => layout switch
        {
            RexLayout.Terminal terminal => new LayoutNode(Block: new(LayoutNode.TerminalFlavor, terminal.Label, ToOptions(terminal))),
            RexLayout.Split split => new LayoutNode(Split: new(split.Direction, split.Ratio, ToNode(split.Before), ToNode(split.After))),
            _ => throw new ArgumentOutOfRangeException(nameof(layout), layout, "Unknown layout."),
        };

    public static RexSplitResult ToResult(NewSplitResponse response) => new(response.BlockIds, response.SplitIds ?? []);

    /// <summary>The window that holds <paramref name="blockId"/>, or null when no window does.</summary>
    public static RexWindowLayout? FindWindow(SessionViewResponse view, string blockId)
        => view.Windows.FirstOrDefault(window => window.Layers.Any(layer => layer.Blocks.Any(block => block.BlockId == blockId))) is { } found
            ? ToLayout(found, view.ActiveWindowId)
            : null;

    private static TerminalOptions ToOptions(RexLayout.Terminal terminal)
    {
        var options = terminal.Options;
        // Rex refuses it otherwise: "interactive applies only to a command run through a shell".
        if (options is { Interactive: true } && (options.Shell is null || terminal.Command.Count == 0))
        {
            throw new ArgumentException($"Terminal {terminal.Label} is interactive, which needs a command and a shell to run it in.", nameof(terminal));
        }

        return new TerminalOptions(
            terminal.Command,
            options?.Shell ?? TerminalOptions.NoShell,
            terminal.WorkingDirectory,
            options?.Environment is { Count: > 0 } environment ? environment : null,
            options is { KeepOpen: true } ? new TerminalOptions.ExitOptions(OnCompletion: false) : null,
            options is { Interactive: true } ? true : null);
    }

    private static RexWindowLayout ToLayout(SessionViewResponse.Window window, string? activeWindowId)
    {
        List<RexBlock> blocks = [.. window.Layers.SelectMany(layer => layer.Blocks).Select(block => new RexBlock(block.BlockId, block.Label ?? string.Empty))];
        var labels = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var block in blocks)
        {
            labels.TryAdd(block.BlockId, block.Label);
        }

        var tiled = window.Layers.FirstOrDefault(layer => layer.Kind is null or SessionViewResponse.Layer.Tiled)?.Layout;
        return new RexWindowLayout(
            window.WindowId,
            window.Label ?? string.Empty,
            window.WindowId == activeWindowId,
            window.FocusedBlockId,
            window.ZoomedBlockId,
            tiled is null ? null : ToNode(tiled, labels),
            blocks);
    }

    private static RexLayoutNode ToNode(SessionViewResponse.ViewNode node, Dictionary<string, string> labels)
    {
        var rect = node.Rect is [var x, var y, var width, var height] ? new RexRect(x, y, width, height) : default;
        return node switch
        {
            { Split: { } split } => new RexLayoutNode.Split(
                rect, split.SplitId, split.Direction, split.Ratio, ToNode(split.Before, labels), ToNode(split.After, labels)),
            { BlockId: { } blockId } => new RexLayoutNode.Block(rect, blockId, labels.GetValueOrDefault(blockId, string.Empty)),
            _ => throw new RexProtocolException($"{SessionViewRequest.MethodName} returned a layout node with neither a block nor a split."),
        };
    }
}
