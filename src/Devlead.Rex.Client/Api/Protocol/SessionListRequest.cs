namespace Devlead.Rex.Client.Api.Protocol;

/// <summary>session.list: lists the sessions on the server.</summary>
public sealed record SessionListRequest : IRexRequest<SessionListResponse>
{
    public const string MethodName = "session.list";

    string IRexRequest<SessionListResponse>.Method => MethodName;
}
