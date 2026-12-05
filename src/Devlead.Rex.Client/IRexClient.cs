namespace Devlead.Rex.Client;

/// <summary>
/// The Rex operations an app uses to build and tear down its layout.
/// </summary>
public interface IRexClient : IAsyncDisposable
{
    /// <summary>How this client reaches Rex, for logging.</summary>
    string Transport { get; }

    /// <summary>
    /// Opens a terminal running <paramref name="command"/> beside <paramref name="anchorBlock"/>,
    /// giving it <paramref name="ratioPercent"/> percent of the anchor's space. Returns the new block's ID.
    /// </summary>
    Task<string> SplitAsync(
        string anchorBlock,
        RexSplit split,
        int ratioPercent,
        string label,
        bool focus,
        string workingDirectory,
        IReadOnlyList<string> command,
        CancellationToken cancellationToken);

    /// <summary>
    /// Opens a whole <paramref name="layout"/> of terminals and nested splits beside <paramref name="anchorBlock"/> in
    /// one call, giving it <paramref name="ratio"/> (between 0 and 1) of the anchor's space.
    /// </summary>
    /// <remarks>
    /// Rex evens out the ratios inside <paramref name="layout"/> shortly after it splits into a window that already has
    /// panes, so set them again with <see cref="ResizeAsync"/> if they matter. <see cref="NewWindowAsync"/> keeps them.
    /// </remarks>
    Task<RexSplitResult> SplitAsync(
        string anchorBlock,
        RexSplit split,
        double ratio,
        RexLayout layout,
        bool focus,
        CancellationToken cancellationToken);

    /// <summary>
    /// Moves the border between two blocks so <paramref name="beforeBlock"/> (left or top) gets <paramref name="ratio"/> of their split.
    /// </summary>
    Task ResizeAsync(string beforeBlock, string afterBlock, RexDirection direction, double ratio, CancellationToken cancellationToken);

    /// <summary>Sets the title Rex shows for a block.</summary>
    Task SetBlockLabelAsync(string blockId, string label, CancellationToken cancellationToken);

    /// <summary>Lists the blocks in the same tab as <paramref name="blockId"/>, including it.</summary>
    Task<IReadOnlyList<RexBlock>> GetWindowBlocksAsync(string blockId, CancellationToken cancellationToken);

    /// <summary>
    /// Reads the layout of the tab that holds <paramref name="blockId"/>: its splits with their ratios, where each pane
    /// sits, and which block has focus or is zoomed. Null when no tab holds the block.
    /// </summary>
    Task<RexWindowLayout?> GetWindowLayoutAsync(string blockId, CancellationToken cancellationToken);

    /// <summary>
    /// Focuses a block, which also makes its tab the one Rex shows. Focusing another block in a zoomed tab ends the zoom.
    /// </summary>
    Task FocusBlockAsync(string blockId, CancellationToken cancellationToken);

    /// <summary>
    /// Makes a block fill its tab (<paramref name="zoom"/> true), puts it back (false), or toggles (null).
    /// Returns whether it is zoomed now.
    /// </summary>
    Task<bool> ZoomBlockAsync(string blockId, bool? zoom, CancellationToken cancellationToken);

    /// <summary>Swaps the places of two blocks.</summary>
    Task SwapBlocksAsync(string blockId, string otherBlockId, CancellationToken cancellationToken);

    /// <summary>
    /// Opens a new tab named <paramref name="label"/> with <paramref name="layout"/>, in the session that holds
    /// <paramref name="sessionBlock"/>. <paramref name="focus"/> makes it the tab Rex shows.
    /// </summary>
    Task<RexWindowResult> NewWindowAsync(string sessionBlock, string label, RexLayout layout, bool focus, CancellationToken cancellationToken);

    /// <summary>Sets the title of the tab that holds <paramref name="blockId"/>.</summary>
    Task SetWindowLabelAsync(string blockId, string label, CancellationToken cancellationToken);

    /// <summary>Closes a block. Failures are logged, not thrown, so cleanup can carry on.</summary>
    Task CloseBlockAsync(string blockId, CancellationToken cancellationToken);

    /// <summary>
    /// Closes the tab that holds <paramref name="blockId"/>, with every block in it. Failures are logged, not thrown,
    /// so cleanup can carry on.
    /// </summary>
    Task CloseWindowAsync(string blockId, CancellationToken cancellationToken);
}
