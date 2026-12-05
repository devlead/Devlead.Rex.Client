namespace Devlead.Rex.Client.Api.Protocol;

/// <summary>session.focus_block: focuses a block, and makes its window the active one.</summary>
/// <param name="SessionId">The session, or null when rex api call -s names it.</param>
/// <param name="BlockId">The block.</param>
public sealed record FocusBlockRequest(string? SessionId, string BlockId) : IRexRequest<RexEmptyResponse>
{
    public const string MethodName = "session.focus_block";

    string IRexRequest<RexEmptyResponse>.Method => MethodName;
}
