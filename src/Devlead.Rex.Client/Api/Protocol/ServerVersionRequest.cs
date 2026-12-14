namespace Devlead.Rex.Client.Api.Protocol;

/// <summary>server.version: the Rex version the server runs and how it was built. Every revision has it.</summary>
public sealed record ServerVersionRequest : IRexRequest<ServerVersionResponse>
{
    public const string MethodName = "server.version";

    string IRexRequest<ServerVersionResponse>.Method => MethodName;
}
