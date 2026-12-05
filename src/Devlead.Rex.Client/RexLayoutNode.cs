namespace Devlead.Rex.Client;

/// <summary>
/// A node of a window's layout as Rex shows it now: a block, or a split of two nodes.
/// </summary>
/// <param name="Rect">Where the node sits in the window.</param>
public abstract record RexLayoutNode(RexRect Rect)
{
    /// <summary>A pane.</summary>
    /// <param name="Rect">Where the pane sits in the window.</param>
    /// <param name="BlockId">Its block.</param>
    /// <param name="Label">The block's title.</param>
    public sealed record Block(RexRect Rect, string BlockId, string Label) : RexLayoutNode(Rect);

    /// <summary>Two nodes beside each other.</summary>
    /// <param name="Rect">Where the split sits in the window.</param>
    /// <param name="SplitId">The split, which session.new_split also takes as an anchor.</param>
    /// <param name="Direction">Side by side or one above the other.</param>
    /// <param name="Ratio">The before (left or top) part's share.</param>
    /// <param name="Before">The left or top part.</param>
    /// <param name="After">The right or bottom part.</param>
    public sealed record Split(
        RexRect Rect,
        string SplitId,
        RexDirection Direction,
        double Ratio,
        RexLayoutNode Before,
        RexLayoutNode After) : RexLayoutNode(Rect);
}
