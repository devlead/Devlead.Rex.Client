namespace Devlead.Rex.Client.Api.Protocol;

/// <summary>session.swap_blocks: swaps the places of two blocks.</summary>
/// <param name="SessionId">The session, or null when rex api call -s names it.</param>
/// <param name="BlockId">One block.</param>
/// <param name="OtherBlockId">The other block.</param>
public sealed record SwapBlocksRequest(string? SessionId, string BlockId, string OtherBlockId) : IRexRequest<RexEmptyResponse>
{
    public const string MethodName = "session.swap_blocks";

    string IRexRequest<RexEmptyResponse>.Method => MethodName;
}
