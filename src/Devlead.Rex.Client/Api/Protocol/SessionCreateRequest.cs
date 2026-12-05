namespace Devlead.Rex.Client.Api.Protocol;

/// <summary>session.create: creates a session. Without initial windows it has none.</summary>
public sealed record SessionCreateRequest(string? Label) : IRexRequest<SessionCreateResponse>
{
    public const string MethodName = "session.create";

    string IRexRequest<SessionCreateResponse>.Method => MethodName;
}
