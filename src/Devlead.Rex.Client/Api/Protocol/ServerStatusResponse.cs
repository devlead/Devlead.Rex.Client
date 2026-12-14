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
    string? LogPath = null)
{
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
