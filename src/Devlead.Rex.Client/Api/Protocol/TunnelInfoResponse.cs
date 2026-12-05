namespace Devlead.Rex.Client.Api.Protocol;

/// <summary>The answer to <see cref="TunnelInfoRequest"/>.</summary>
/// <param name="Flavor">dial or listen.</param>
/// <param name="Target">For a dial tunnel, host:port or the socket path it connects to.</param>
/// <param name="Address">For a listen tunnel, address:port or the socket path it listens on, with a picked port.</param>
/// <param name="RequestedPath">For a tunnel on a Unix socket, the path option exactly as it was sent.</param>
/// <param name="SshAgent">True for the SSH agent tunnel of the session.</param>
/// <param name="ClientAddress">For a dial tunnel, where its owner said it listens.</param>
/// <param name="ClientTarget">For a listen tunnel, where its owner said it connects to.</param>
/// <param name="LastOwner">The client that owned the tunnel most recently, which may be gone.</param>
/// <param name="Connections">How many connections it relays now.</param>
public sealed record TunnelInfoResponse(
    string Flavor,
    string? Target,
    string? Address,
    string? RequestedPath,
    bool? SshAgent,
    string? ClientAddress,
    string? ClientTarget,
    string? LastOwner,
    int Connections)
{
    public const string Dial = "dial";
    public const string Listen = "listen";
}
