namespace Devlead.Rex.Client;

/// <summary>
/// A network plugin the Rex server was started with, such as rex-net-foo for foo://studio, in
/// <see cref="RexServerStatus.NetworkPlugins"/>.
/// </summary>
/// <param name="Network">The network's name, which is also its addresses' scheme, such as foo.</param>
/// <param name="State">
/// starting, needs_login, needs_approval, running, failed or disabled. Treat a value you don't know as starting.
/// </param>
/// <param name="Addresses">Its addresses as the user typed them, such as foo://studio.</param>
/// <param name="Address">Where callers on the network reach this machine, while it runs.</param>
/// <param name="AuthUrl">
/// The link to open to sign in, while <paramref name="State"/> is needs_login. The server only sends it to callers on its
/// own Unix socket or named pipe.
/// </param>
/// <param name="Error">A problem, for a person: why it can't run, or one that doesn't stop it.</param>
public sealed record RexNetworkPluginStatus(
    string Network,
    string State,
    IReadOnlyList<string> Addresses,
    string? Address,
    string? AuthUrl,
    string? Error);
