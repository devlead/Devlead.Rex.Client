namespace Devlead.Rex.Client.Api.Protocol;

/// <summary>session.destroy: ends a session and every block in it.</summary>
public sealed record SessionDestroyRequest(string SessionId) : IRexRequest<RexEmptyResponse>
{
    public const string MethodName = "session.destroy";

    string IRexRequest<RexEmptyResponse>.Method => MethodName;
}
