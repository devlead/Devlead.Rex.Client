using Devlead.Rex.Client.Api.Protocol;

namespace Devlead.Rex.Client;

/// <summary>What <see cref="IRexClient.GetServerStatusAsync"/> reports about the Rex server, as rex server status shows it.</summary>
/// <param name="RexVersion">The Rex version the server runs, such as 1.0.1.</param>
/// <param name="ApiRevision">The newest API revision the server speaks.</param>
/// <param name="ApiMinRevision">The oldest API revision the server speaks; null for servers before revision 41.</param>
/// <param name="Pid">The server's process ID.</param>
/// <param name="StartedAt">When the server started.</param>
/// <param name="SessionCount">How many sessions the server has.</param>
/// <param name="ExitEmpty">Whether the server exits when its last session closes.</param>
/// <param name="InstanceId">Identifies this run of the server; it changes on restart.</param>
/// <param name="HostId">Identifies the machine's Rex host; it stays across restarts.</param>
/// <param name="Tailscale">Built-in Tailscale's state, or null if the server didn't say.</param>
/// <param name="Listeners">Where the server listens.</param>
public sealed record RexServerStatus(
    string RexVersion,
    int ApiRevision,
    int? ApiMinRevision,
    int? Pid,
    DateTimeOffset? StartedAt,
    int SessionCount,
    bool ExitEmpty,
    string? InstanceId,
    string? HostId,
    RexTailscaleStatus? Tailscale,
    IReadOnlyList<RexServerListener> Listeners)
{
    internal static RexServerStatus From(ServerStatusResponse status, string? rexVersion)
        => new(
            rexVersion ?? status.RexVersion ?? string.Empty,
            status.ApiRevision ?? Api.RexApiRevision.Oldest,
            status.ApiMinRevision,
            status.Pid,
            status.StartedAt,
            status.SessionCount,
            status.ExitEmpty,
            status.InstanceId,
            status.HostId,
            status.Tailscale is { } tailscale
                ? new(tailscale.State ?? string.Empty, tailscale.DnsName, tailscale.Https?.Url)
                : null,
            [.. (status.Listeners ?? []).Select(listener => new RexServerListener(listener.Endpoint, listener.Transport, listener.Primary))]);
}
