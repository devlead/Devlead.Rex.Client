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
/// <param name="Tailscale">
/// Built-in Tailscale's state, or null if the server didn't say. From Rex 1.1.0-preview.1 Tailscale is a separate
/// program, rex-net-tailscale, and a server without it leaves this out.
/// </param>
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
    /// <summary>The server's block plugins, declared with rex.plugin in init.lua. Empty before Rex 1.1.0-preview.1.</summary>
    public IReadOnlyList<RexPluginStatus> Plugins { get; init; } = [];

    /// <summary>
    /// The network plugins the server was started with, such as rex-net-foo for foo://studio, with their sign-in links.
    /// Empty when there are none, and before Rex 1.1.0-preview.1.
    /// </summary>
    public IReadOnlyList<RexNetworkPluginStatus> NetworkPlugins { get; init; } = [];

    /// <summary>Pairing's state; null when the server can't pair, or doesn't tell this caller.</summary>
    public RexPairingStatus? Pairing { get; init; }

    /// <summary>What the machine's device policy allows; null when the server didn't say.</summary>
    public RexDevicePolicy? DevicePolicy { get; init; }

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
            [.. (status.Listeners ?? []).Select(listener => new RexServerListener(listener.Endpoint, listener.Transport, listener.Primary))])
        {
            Plugins = [.. (status.Plugins ?? []).Select(plugin => new RexPluginStatus(
                plugin.Name,
                plugin.Availability is null,
                plugin.Availability?.State,
                plugin.Availability?.Reason,
                plugin.Pid,
                plugin.Version,
                plugin.Restarts ?? 0,
                plugin.LastError is { } error
                    ? error.PluginMessage is { } detail ? $"{error.Message}: {detail}" : error.Message
                    : null))],
            NetworkPlugins = [.. (status.NetworkPlugins ?? []).Select(plugin => new RexNetworkPluginStatus(
                plugin.Network, plugin.State, plugin.Addresses ?? [], plugin.Address, plugin.AuthUrl, plugin.Error))],
            Pairing = status.Pairing is { } pairing ? new(pairing.State ?? "starting", pairing.Error, pairing.OpenUntil) : null,
            DevicePolicy = status.DevicePolicy is { } policy ? Policy(policy) : null,
        };

    private static RexDevicePolicy Policy(ServerStatusResponse.Policy policy)
    {
        var features = new Dictionary<string, RexPolicyFeature>(StringComparer.Ordinal);
        Add("remote_access", policy.RemoteAccess);
        Add("tailscale", policy.Tailscale);
        Add("anonymous", policy.Anonymous);
        Add("pairing", policy.Pairing);
        Add("network_plugins", policy.NetworkPlugins);
        return new(policy.Managed, policy.ManagedBy, policy.MinimumVersion, features);

        void Add(string name, ServerStatusResponse.PolicyRule? rule)
        {
            if (rule is not null)
            {
                features[name] = new(rule.Allowed, rule.Cause, rule.Key, rule.Reason);
            }
        }
    }
}
