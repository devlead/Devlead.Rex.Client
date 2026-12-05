namespace Devlead.Rex.Client.Api.Protocol;

/// <summary>session.set_block_label: sets the title Rex shows for a block.</summary>
/// <param name="SessionId">The session, or null when rex api call -s names it.</param>
/// <param name="BlockId">The block.</param>
/// <param name="Label">The new title.</param>
public sealed record SetBlockLabelRequest(string? SessionId, string BlockId, string Label) : IRexRequest<RexEmptyResponse>
{
    public const string MethodName = "session.set_block_label";

    string IRexRequest<RexEmptyResponse>.Method => MethodName;
}
