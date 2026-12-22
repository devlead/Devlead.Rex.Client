namespace Devlead.Rex.Client.Api.Protocol;

/// <summary>
/// server.config_reload: makes the server read its configuration file, usually init.lua, again, and restart the block
/// plugins it declares. Only callers on the server's own Unix socket or named pipe may call it. Every revision.
/// </summary>
public sealed record ConfigReloadRequest : IRexRequest<ConfigReloadResponse>
{
    public const string MethodName = "server.config_reload";

    string IRexRequest<ConfigReloadResponse>.Method => MethodName;
}
