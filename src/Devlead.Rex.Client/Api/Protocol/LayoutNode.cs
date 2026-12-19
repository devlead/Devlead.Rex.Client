namespace Devlead.Rex.Client.Api.Protocol;

/// <summary>
/// A node of the layout tree session.new_split and session.new_window open: either one block or a split of two nodes.
/// </summary>
/// <param name="Block">The block this node opens.</param>
/// <param name="Split">The split this node opens.</param>
public sealed record LayoutNode(LayoutNode.LayoutBlock? Block = null, LayoutNode.LayoutSplit? Split = null)
{
    /// <summary>The flavor of a terminal running a command.</summary>
    public const string TerminalFlavor = "com.superlogical.terminal.shell";

    /// <param name="Flavor">What kind of block, such as <see cref="TerminalFlavor"/>.</param>
    /// <param name="Label">The title Rex shows.</param>
    /// <param name="Options">The flavor's settings, such as a terminal's <see cref="TerminalOptions"/>, or null for its defaults.</param>
    public sealed record LayoutBlock(string Flavor, string Label, JsonElement? Options = null);

    /// <param name="Direction">Side by side or one above the other.</param>
    /// <param name="Ratio">The before (left or top) part's share.</param>
    /// <param name="Before">The left or top part.</param>
    /// <param name="After">The right or bottom part.</param>
    public sealed record LayoutSplit(RexDirection Direction, double Ratio, LayoutNode Before, LayoutNode After);
}
