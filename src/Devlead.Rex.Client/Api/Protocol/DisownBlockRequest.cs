namespace Devlead.Rex.Client.Api.Protocol;

/// <summary>session.disown_block: gives up the calling client's claim on blocks, so another client sizes them.</summary>
public sealed record DisownBlockRequest(string SessionId, IReadOnlyList<string> BlockIds) : IRexRequest<RexEmptyResponse>
{
    public const string MethodName = "session.disown_block";

    string IRexRequest<RexEmptyResponse>.Method => MethodName;
}
