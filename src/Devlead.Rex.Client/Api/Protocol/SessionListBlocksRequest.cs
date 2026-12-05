namespace Devlead.Rex.Client.Api.Protocol;

/// <summary>session.list_blocks: every block in a session, including detached ones.</summary>
public sealed record SessionListBlocksRequest(string SessionId) : IRexRequest<SessionListBlocksResponse>
{
    public const string MethodName = "session.list_blocks";

    string IRexRequest<SessionListBlocksResponse>.Method => MethodName;
}
