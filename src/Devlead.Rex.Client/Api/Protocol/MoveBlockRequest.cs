namespace Devlead.Rex.Client.Api.Protocol;

/// <summary>
/// session.move_block: moves a block, or places a detached one, in a new split beside another block. How a block made
/// with session.new_block, such as one on another host, gets into a window.
/// </summary>
/// <param name="SessionId">The session, or null when rex api call -s names it.</param>
/// <param name="BlockId">The block to move.</param>
/// <param name="AnchorBlockId">The block to place it beside, which must be in a window.</param>
/// <param name="Direction">Side by side or one above the other.</param>
/// <param name="Side"><see cref="NewSplitRequest.Before"/> or <see cref="NewSplitRequest.After"/>: where the moved block goes.</param>
/// <param name="Ratio">The before (left or top) part's share.</param>
public sealed record MoveBlockRequest(
    string? SessionId,
    string BlockId,
    string AnchorBlockId,
    RexDirection Direction,
    string Side,
    double Ratio) : IRexRequest<MoveBlockResponse>
{
    public const string MethodName = "session.move_block";

    string IRexRequest<MoveBlockResponse>.Method => MethodName;
}
