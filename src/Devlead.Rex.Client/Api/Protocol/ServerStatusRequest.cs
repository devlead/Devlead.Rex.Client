namespace Devlead.Rex.Client.Api.Protocol;

/// <summary>server.status: the server's identity, session count, listeners and Tailscale status. Every revision has it.</summary>
public sealed record ServerStatusRequest : IRexRequest<ServerStatusResponse>
{
    public const string MethodName = "server.status";

    string IRexRequest<ServerStatusResponse>.Method => MethodName;
}
