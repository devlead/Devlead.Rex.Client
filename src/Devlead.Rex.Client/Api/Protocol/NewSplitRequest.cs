namespace Devlead.Rex.Client.Api.Protocol;

/// <summary>session.new_split: opens a layout of blocks in a new split beside an anchor block.</summary>
/// <param name="SessionId">The session that holds the anchor, or null when rex api call -s names it.</param>
/// <param name="AnchorId">The block to split. The server also takes a split ID.</param>
/// <param name="Direction">Side by side or one above the other.</param>
/// <param name="Side">before (left or top) or after (right or bottom) the anchor.</param>
/// <param name="Ratio">The before part's share of the split.</param>
/// <param name="Focus">Whether the new block takes focus.</param>
/// <param name="Layout">The block, or tree of splits and blocks, to open.</param>
/// <param name="IdempotencyKey">Makes a retried call open the layout once.</param>
/// <remarks>
/// Splitting into a window that already has panes evens out the ratios inside <paramref name="Layout"/>; a later
/// session.resize_pane sticks.
/// </remarks>
public sealed record NewSplitRequest(
    string? SessionId,
    string AnchorId,
    RexDirection Direction,
    string Side,
    double Ratio,
    bool Focus,
    LayoutNode Layout,
    string? IdempotencyKey = null) : IRexRequest<NewSplitResponse>
{
    public const string MethodName = "session.new_split";
    public const string Before = "before";
    public const string After = "after";
    public const string TerminalFlavor = LayoutNode.TerminalFlavor;

    string IRexRequest<NewSplitResponse>.Method => MethodName;
}
