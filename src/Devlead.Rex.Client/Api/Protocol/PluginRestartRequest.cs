namespace Devlead.Rex.Client.Api.Protocol;

/// <summary>
/// server.plugin_restart: restarts one of the server's block plugins. Only callers on the server's own Unix socket or
/// named pipe may call it. API revision 57.
/// </summary>
/// <param name="Name">The plugin's name, as server.status lists it in plugins.</param>
public sealed record PluginRestartRequest(string Name) : IRexRequest<RexEmptyResponse>
{
    public const string MethodName = "server.plugin_restart";

    string IRexRequest<RexEmptyResponse>.Method => MethodName;
}
