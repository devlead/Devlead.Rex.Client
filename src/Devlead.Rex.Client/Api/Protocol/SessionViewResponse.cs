namespace Devlead.Rex.Client.Api.Protocol;

/// <summary>The answer to <see cref="SessionViewRequest"/>, cut down to what the client reads.</summary>
/// <param name="Windows">The session's windows (tabs).</param>
/// <param name="ActiveWindowId">The window the session shows.</param>
public sealed record SessionViewResponse(IReadOnlyList<SessionViewResponse.Window> Windows, string? ActiveWindowId = null)
{
    /// <param name="WindowId">The window.</param>
    /// <param name="Layers">Its tiled layer and any floating ones.</param>
    /// <param name="Label">The tab's title.</param>
    /// <param name="FocusedBlockId">The block with focus.</param>
    /// <param name="ZoomedBlockId">The block filling the window, if one is zoomed.</param>
    public sealed record Window(
        string WindowId,
        IReadOnlyList<Layer> Layers,
        string? Label = null,
        string? FocusedBlockId = null,
        string? ZoomedBlockId = null);

    /// <param name="Blocks">The layer's blocks.</param>
    /// <param name="Kind"><see cref="Tiled"/> or floating.</param>
    /// <param name="Layout">The layer's layout tree.</param>
    public sealed record Layer(IReadOnlyList<ViewBlock> Blocks, string? Kind = null, ViewNode? Layout = null)
    {
        /// <summary>The layer that tiles the window, which every window has.</summary>
        public const string Tiled = "tiled";
    }

    /// <summary>A node of a layer's layout tree: a block or a split.</summary>
    /// <param name="Rect">x, y, width and height, as shares of the window.</param>
    /// <param name="BlockId">The block, for a leaf.</param>
    /// <param name="Split">The split, for an inner node.</param>
    public sealed record ViewNode(IReadOnlyList<double> Rect, string? BlockId = null, ViewSplit? Split = null);

    /// <param name="SplitId">The split.</param>
    /// <param name="Direction">Side by side or one above the other.</param>
    /// <param name="Ratio">The before (left or top) part's share.</param>
    /// <param name="Before">The left or top part.</param>
    /// <param name="After">The right or bottom part.</param>
    public sealed record ViewSplit(string SplitId, RexDirection Direction, double Ratio, ViewNode Before, ViewNode After);

    /// <param name="BlockId">The block.</param>
    /// <param name="Label">Its label.</param>
    /// <param name="Flavor">Its flavor, such as com.superlogical.terminal.shell.</param>
    /// <param name="Host">
    /// The host it runs on, as the ID of a record from hosts.list; null when it runs on this server, and on servers before
    /// revision 57.
    /// </param>
    public sealed record ViewBlock(string BlockId, string? Label, string? Flavor = null, string? Host = null);
}
