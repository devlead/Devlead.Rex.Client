namespace Devlead.Rex.Client.Api.Protocol;

/// <summary>
/// The answer to <see cref="ServerStatusRequest"/>, and what rex server status --json prints, which adds
/// <paramref name="RexVersion"/>, <paramref name="Endpoint"/> and <paramref name="LogPath"/>.
/// </summary>
/// <param name="ApiRevision">The newest API revision the server speaks.</param>
/// <param name="ApiMinRevision">The oldest API revision the server speaks; left out by servers before revision 41.</param>
/// <param name="Pid">The server's process ID.</param>
/// <param name="InstanceId">Identifies this run of the server; it changes on restart.</param>
/// <param name="HostId">Identifies the machine's Rex host; it stays across restarts.</param>
/// <param name="StartedAt">When the server started.</param>
/// <param name="ExitEmpty">Whether the server exits when its last session closes.</param>
/// <param name="SessionCount">How many sessions the server has.</param>
/// <param name="Tailscale">Built-in Tailscale's state.</param>
/// <param name="Listeners">Where the server listens.</param>
/// <param name="RexVersion">The Rex version; only the CLI prints it, the API has server.version.</param>
/// <param name="Endpoint">The endpoint the CLI reached the server on.</param>
/// <param name="LogPath">The server's log file, as the CLI prints it.</param>
/// <param name="Plugins">The block plugins, from revision 57.</param>
/// <param name="NetworkPlugins">The network plugins the server was started with, from revision 57.</param>
/// <param name="Pairing">Pairing's state, for callers on the server's own socket or pipe.</param>
/// <param name="DevicePolicy">What the machine's device policy allows.</param>
public sealed record ServerStatusResponse(
    int? ApiRevision = null,
    int? ApiMinRevision = null,
    int? Pid = null,
    string? InstanceId = null,
    string? HostId = null,
    DateTimeOffset? StartedAt = null,
    bool ExitEmpty = false,
    int SessionCount = 0,
    ServerStatusResponse.TailscaleStatus? Tailscale = null,
    IReadOnlyList<ServerStatusResponse.Listener>? Listeners = null,
    string? RexVersion = null,
    string? Endpoint = null,
    string? LogPath = null,
    IReadOnlyList<ServerStatusResponse.Plugin>? Plugins = null,
    IReadOnlyList<ServerStatusResponse.NetworkPlugin>? NetworkPlugins = null,
    ServerStatusResponse.PairingStatus? Pairing = null,
    ServerStatusResponse.Policy? DevicePolicy = null)
{
    /// <param name="Name">The plugin's name, as rex.plugin declares it in init.lua.</param>
    /// <param name="Availability">Why it can't run blocks now; null while it runs.</param>
    /// <param name="Pid">Its process ID, while it runs.</param>
    /// <param name="Version">The version it reported when it last started.</param>
    /// <param name="Restarts">How many times the server started it again.</param>
    /// <param name="LastError">Its most recent problem, such as a crash.</param>
    public sealed record Plugin(
        string Name,
        BlockCreatorListResponse.Availability? Availability = null,
        int? Pid = null,
        string? Version = null,
        int? Restarts = null,
        PluginError? LastError = null);

    /// <param name="Message">The problem, in the server's words.</param>
    /// <param name="PluginMessage">The plugin's own explanation.</param>
    /// <param name="At">When it happened.</param>
    public sealed record PluginError(string Message, string? PluginMessage = null, DateTimeOffset? At = null);

    /// <param name="Network">The network's name, also its addresses' scheme, such as foo for foo://studio.</param>
    /// <param name="State">starting, needs_login, needs_approval, running, failed or disabled.</param>
    /// <param name="Addresses">Its addresses as the user typed them.</param>
    /// <param name="Address">Where callers on the network reach this machine, while running.</param>
    /// <param name="AuthUrl">The link to sign in with, while needs_login; only for callers on the server's socket or pipe.</param>
    /// <param name="Error">A problem, for a person.</param>
    public sealed record NetworkPlugin(
        string Network,
        string State,
        IReadOnlyList<string>? Addresses = null,
        string? Address = null,
        string? AuthUrl = null,
        string? Error = null);

    /// <param name="State">off, starting or on.</param>
    /// <param name="Error">Why pairing couldn't come online.</param>
    /// <param name="OpenUntil">Until when a new device can ask to pair.</param>
    public sealed record PairingStatus(string? State, string? Error = null, DateTimeOffset? OpenUntil = null);

    /// <param name="Managed">Whether the machine has a device policy.</param>
    /// <param name="ManagedBy">The organization that manages the machine.</param>
    /// <param name="MinimumVersion">The oldest Rex version that may use remote features.</param>
    /// <param name="RemoteAccess">Whether remote access is allowed.</param>
    /// <param name="Tailscale">Whether built-in Tailscale is allowed.</param>
    /// <param name="Anonymous">Whether listeners that let anyone in are allowed.</param>
    /// <param name="Pairing">Whether pairing is allowed.</param>
    /// <param name="NetworkPlugins">Whether network plugins are allowed.</param>
    public sealed record Policy(
        bool Managed = false,
        string? ManagedBy = null,
        string? MinimumVersion = null,
        PolicyRule? RemoteAccess = null,
        PolicyRule? Tailscale = null,
        PolicyRule? Anonymous = null,
        PolicyRule? Pairing = null,
        PolicyRule? NetworkPlugins = null);

    /// <param name="Allowed">Whether the user may turn the feature on.</param>
    /// <param name="Cause">Why it's off: key, untrusted or minimum_version.</param>
    /// <param name="Key">The policy key that turned it off.</param>
    /// <param name="Reason">Why it's off, for a person.</param>
    public sealed record PolicyRule(bool Allowed, string? Cause = null, string? Key = null, string? Reason = null);

    /// <param name="State">Such as off, needs_login or running.</param>
    /// <param name="DnsName">The server's name on the tailnet.</param>
    /// <param name="TailnetName">The tailnet's name.</param>
    /// <param name="Https">Whether HTTPS is available on the tailnet, and its URL.</param>
    public sealed record TailscaleStatus(string? State, string? DnsName = null, string? TailnetName = null, HttpsStatus? Https = null);

    /// <param name="State">Such as available.</param>
    /// <param name="Url">The server's HTTPS URL on the tailnet.</param>
    public sealed record HttpsStatus(string? State, string? Url = null);

    /// <param name="Endpoint">The endpoint, as clients name it.</param>
    /// <param name="Transport">Such as unix, named_pipe or tcp.</param>
    /// <param name="Admission">How the listener lets clients in, such as peer_credentials.</param>
    /// <param name="Primary">Whether it's the server's main listener.</param>
    public sealed record Listener(string Endpoint, string? Transport = null, string? Admission = null, bool Primary = false);
}
