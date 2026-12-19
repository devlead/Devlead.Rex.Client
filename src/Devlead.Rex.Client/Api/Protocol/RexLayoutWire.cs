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

    /// <summary>session.new_block for one block of a layout, which <see cref="MoveBeside"/> then places.</summary>
    /// <param name="sessionId">The session.</param>
    /// <param name="block">A terminal or a block; not a split.</param>
    /// <param name="hostId">The host to run it on, as host:&lt;uuid&gt;, or null for the session's server.</param>
    /// <exception cref="ArgumentException"><paramref name="block"/> is a split.</exception>
    public static SessionNewBlockRequest NewBlock(string sessionId, RexLayout block, string? hostId)
        => block switch
        {
            RexLayout.Terminal terminal => new(sessionId, LayoutNode.TerminalFlavor, terminal.Label, ToOptionsElement(terminal), hostId),
            RexLayout.Block other => new(sessionId, other.Flavor, other.Label, other.Options, hostId),
            _ => throw new ArgumentException("A new block is a terminal or a block, not a split.", nameof(block)),
        };

    /// <summary>session.move_block, placing <paramref name="blockId"/> beside the anchor as <see cref="NewSplit"/> would.</summary>
    public static MoveBlockRequest MoveBeside(string? sessionId, string blockId, string anchorBlock, RexSplit split, double ratio)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(ratio);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(ratio, 1);

        var newIsBefore = split is RexSplit.Left or RexSplit.Above;
        return new MoveBlockRequest(
            sessionId,
            blockId,
            anchorBlock,
            split is RexSplit.Left or RexSplit.Right ? RexDirection.Horizontal : RexDirection.Vertical,
            newIsBefore ? NewSplitRequest.Before : NewSplitRequest.After,
            newIsBefore ? ratio : Math.Round(1 - ratio, 10));
    }

    /// <summary>
    /// The ID of the host a block runs on: <paramref name="host"/> itself when it's an ID, or the ID of the host in
    /// <paramref name="hosts"/> with that label, ignoring case, as rex split --host does.
    /// </summary>
    /// <exception cref="ArgumentException">No host has that label.</exception>
    public static string HostId(string host, HostsListResponse hosts)
    {
        if (host.StartsWith(HostIdPrefix, StringComparison.Ordinal))
        {
            return host;
        }

        var listed = hosts.Hosts ?? [];
        return listed.FirstOrDefault(candidate => string.Equals(candidate.Label, host, StringComparison.OrdinalIgnoreCase))?.Id
            ?? throw new ArgumentException(
                listed.Count == 0
                    ? $"The Rex server has no host named \"{host}\"; it has no hosts."
                    : $"The Rex server has no host named \"{host}\". Its hosts are {string.Join(", ", listed.Select(candidate => candidate.Label))}.",
                nameof(host));
    }

    /// <summary>What a host's ID starts with.</summary>
    public const string HostIdPrefix = "host:";

    public static NewWindowRequest NewWindow(string? sessionId, string label, RexLayout layout, bool focus)
        => new(sessionId, label, focus, ToNode(layout), NewIdempotencyKey());

    public static LayoutNode ToNode(RexLayout layout)
        => layout switch
        {
            RexLayout.Terminal terminal => new LayoutNode(Block: new(LayoutNode.TerminalFlavor, terminal.Label, ToOptionsElement(terminal))),
            RexLayout.Block block => new LayoutNode(Block: new(block.Flavor, block.Label, block.Options)),
            RexLayout.Split split => new LayoutNode(Split: new(split.Direction, split.Ratio, ToNode(split.Before), ToNode(split.After))),
            _ => throw new ArgumentOutOfRangeException(nameof(layout), layout, "Unknown layout."),
        };

    public static RexSplitResult ToResult(NewSplitResponse response) => new(response.BlockIds, response.SplitIds ?? []);

    /// <summary>The window that holds <paramref name="blockId"/>, or null when no window does.</summary>
    public static RexWindowLayout? FindWindow(SessionViewResponse view, string blockId)
        => view.Windows.FirstOrDefault(window => window.Layers.Any(layer => layer.Blocks.Any(block => block.BlockId == blockId))) is { } found
            ? ToLayout(found, view.ActiveWindowId)
            : null;

    /// <summary>A terminal's options, as session.new_block and a layout's block take them.</summary>
    public static JsonElement ToOptionsElement(RexLayout.Terminal terminal)
        => JsonSerializer.SerializeToElement(ToOptions(terminal), RexJsonContext.Default.TerminalOptions);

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
        List<RexBlock> blocks = [.. window.Layers.SelectMany(layer => layer.Blocks).Select(block => new RexBlock(block.BlockId, block.Label ?? string.Empty, block.Flavor, block.Host))];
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
