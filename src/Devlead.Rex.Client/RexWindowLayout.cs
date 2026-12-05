namespace Devlead.Rex.Client;

/// <summary>
/// A window (a tab) as Rex shows it now.
/// </summary>
/// <param name="WindowId">The window.</param>
/// <param name="Label">The tab's title.</param>
/// <param name="Active">Whether the session shows this window.</param>
/// <param name="FocusedBlock">The block with focus, if any.</param>
/// <param name="ZoomedBlock">The block filling the window, if one is zoomed.</param>
/// <param name="Root">The tiled panes, or null when the window has none.</param>
/// <param name="Blocks">Every block in the window, tiled or floating.</param>
public sealed record RexWindowLayout(
    string WindowId,
    string Label,
    bool Active,
    string? FocusedBlock,
    string? ZoomedBlock,
    RexLayoutNode? Root,
    IReadOnlyList<RexBlock> Blocks);
