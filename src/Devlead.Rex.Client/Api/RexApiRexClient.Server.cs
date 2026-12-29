using Devlead.Rex.Client.Api.Protocol;

namespace Devlead.Rex.Client.Api;

public sealed partial class RexApiRexClient
{
    /// <remarks>server.status has no Rex version, so server.version is asked alongside it.</remarks>
    public async Task<RexServerStatus> GetServerStatusAsync(CancellationToken cancellationToken)
    {
        var status = api.CallAsync(new ServerStatusRequest(), cancellationToken);
        var version = api.CallAsync(new ServerVersionRequest(), cancellationToken);
        return RexServerStatus.From(await status, (await version).RexVersion);
    }

    public async Task<IReadOnlyList<RexBlockType>> GetBlockTypesAsync(CancellationToken cancellationToken)
    {
        RexUnsupportedException.ThrowIfUnsupported(RexApiFeature.BlockTypes, api.ServerApiRevision, api.Revision);
        return RexBlockType.From(await api.CallAsync(new BlockCreatorListRequest(), cancellationToken));
    }

    public async Task RestartPluginAsync(string name, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        RexUnsupportedException.ThrowIfUnsupported(RexApiFeature.PluginRestart, api.ServerApiRevision, api.Revision);
        await api.CallAsync(new PluginRestartRequest(name), cancellationToken);
    }

    public async Task<RexKeymap> GetKeymapAsync(CancellationToken cancellationToken)
        => RexKeymap.From(await api.CallAsync(new ClientKeymapRequest(), cancellationToken));

    public async Task<RexConfigReload> ReloadConfigAsync(CancellationToken cancellationToken)
        => RexConfigReload.From(await api.CallAsync(new ConfigReloadRequest(), cancellationToken));
}
