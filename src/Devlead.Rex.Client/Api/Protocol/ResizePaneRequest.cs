namespace Devlead.Rex.Client.Api.Protocol;

/// <summary>session.resize_pane: moves the border between two blocks.</summary>
/// <param name="SessionId">The session, or null when rex api call -s names it.</param>
/// <param name="Direction">The split's direction.</param>
/// <param name="BeforeBlockId">The left or top block.</param>
/// <param name="AfterBlockId">The right or bottom block.</param>
/// <param name="Ratio">The before block's share.</param>
public sealed record ResizePaneRequest(
    string? SessionId,
    RexDirection Direction,
    string BeforeBlockId,
    string AfterBlockId,
    double Ratio) : IRexRequest<RexEmptyResponse>
{
    public const string MethodName = "session.resize_pane";

    string IRexRequest<RexEmptyResponse>.Method => MethodName;
}
