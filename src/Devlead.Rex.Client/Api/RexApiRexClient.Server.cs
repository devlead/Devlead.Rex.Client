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
}
