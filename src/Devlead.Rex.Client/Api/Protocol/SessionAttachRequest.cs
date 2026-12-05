namespace Devlead.Rex.Client.Api.Protocol;

/// <summary>session.attach: starts receiving a session's events, which session methods require.</summary>
public sealed record SessionAttachRequest(string SessionId) : IRexRequest<RexEmptyResponse>
{
    public const string MethodName = "session.attach";

    string IRexRequest<RexEmptyResponse>.Method => MethodName;
}
