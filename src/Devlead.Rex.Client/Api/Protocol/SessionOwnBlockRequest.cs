namespace Devlead.Rex.Client.Api.Protocol;

/// <summary>session.own_block: claims blocks for the calling client.</summary>
/// <param name="SessionId">The session the blocks are in.</param>
/// <param name="BlockIds">The blocks to claim.</param>
/// <param name="Mode">take, to own them at once, or request, to own them once their owner gives them up.</param>
public sealed record SessionOwnBlockRequest(string SessionId, IReadOnlyList<string> BlockIds, string Mode)
    : IRexRequest<SessionOwnBlockResponse>
{
    public const string MethodName = "session.own_block";
    public const string Take = "take";

    string IRexRequest<SessionOwnBlockResponse>.Method => MethodName;
}
