namespace Devlead.Rex.Client.Api.Protocol;

/// <summary>session.list_clients: the clients attached to a session, including ones whose connection is lost.</summary>
public sealed record SessionListClientsRequest(string SessionId) : IRexRequest<SessionListClientsResponse>
{
    public const string MethodName = "session.list_clients";

    string IRexRequest<SessionListClientsResponse>.Method => MethodName;
}
