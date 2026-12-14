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

    private async Task<ServerStatusResponse> GetStatusAsync(CancellationToken cancellationToken)
    {
        var status = await RunJsonAsync(["server", "status", "--json"], RexJsonContext.Default.ServerStatusResponse, cancellationToken);
        apiRevision = status.ApiRevision ?? Api.RexApiRevision.Oldest;
        return status;
    }
}
