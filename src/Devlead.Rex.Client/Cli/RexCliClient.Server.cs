using Devlead.Rex.Client.Api.Protocol;

namespace Devlead.Rex.Client.Cli;

public sealed partial class RexCliClient
{
    /// <remarks>rex server status --json has the Rex version too. It also settles <see cref="GetApiRevisionAsync"/>.</remarks>
    public async Task<RexServerStatus> GetServerStatusAsync(CancellationToken cancellationToken)
    {
        var status = await GetStatusAsync(cancellationToken);
        return RexServerStatus.From(status, null);
    }

    public async Task<IReadOnlyList<RexBlockType>> GetBlockTypesAsync(CancellationToken cancellationToken)
    {
        Api.RexUnsupportedException.ThrowIfUnsupported(Api.RexApiFeature.BlockTypes, await GetApiRevisionAsync(cancellationToken));
        return RexBlockType.From(
            await RunJsonAsync(["block", "types", "--json"], RexJsonContext.Default.BlockCreatorListResponse, cancellationToken));
    }

    /// <remarks>rex has no command for it, so it goes through rex api call.</remarks>
    public async Task RestartPluginAsync(string name, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        Api.RexUnsupportedException.ThrowIfUnsupported(Api.RexApiFeature.PluginRestart, await GetApiRevisionAsync(cancellationToken));
        var request = new PluginRestartRequest(name);
        await runner.RunAsync(
            ["api", "call", PluginRestartRequest.MethodName, JsonSerializer.Serialize(request, RexJsonContext.Default.PluginRestartRequest)],
            cancellationToken);
    }

    /// <remarks>rex keymap --json without --request, which asks client.keymap with no bindings of its own.</remarks>
    public async Task<RexKeymap> GetKeymapAsync(CancellationToken cancellationToken)
        => RexKeymap.From(await RunJsonAsync(["keymap", "--json"], RexJsonContext.Default.ClientKeymapResponse, cancellationToken));

    /// <remarks>
    /// Through rex api call rather than rex config reload --json, which exits with an error when the file has one and
    /// would hide the diagnostics.
    /// </remarks>
    public async Task<RexConfigReload> ReloadConfigAsync(CancellationToken cancellationToken)
        => RexConfigReload.From(await RunJsonAsync(
            ["api", "call", ConfigReloadRequest.MethodName, "{}"], RexJsonContext.Default.ConfigReloadResponse, cancellationToken));

    private async Task<ServerStatusResponse> GetStatusAsync(CancellationToken cancellationToken)
    {
        var status = await RunJsonAsync(["server", "status", "--json"], RexJsonContext.Default.ServerStatusResponse, cancellationToken);
        apiRevision = status.ApiRevision ?? Api.RexApiRevision.Oldest;
        return status;
    }
}
