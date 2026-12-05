namespace Devlead.Rex.Client.Api.Protocol;

/// <summary>
/// The options of a dial tunnel, which connects to a fixed target for each stream its owner opens, like ssh -L.
/// </summary>
/// <param name="Host">The host to connect to. Required unless <paramref name="Path"/> is given.</param>
/// <param name="Port">The port to connect to. Required unless <paramref name="Path"/> is given.</param>
/// <param name="Path">The Unix socket on the server to connect to, absolute or starting with ~/.</param>
/// <param name="ClientAddress">Where the owner listens, for showing to people. Up to 255 bytes.</param>
public sealed record TunnelDialOptions(string? Host, int? Port, string? Path, string? ClientAddress)
{
    public const string Creator = "com.superlogical.tunnel";
    public const string Flavor = "com.superlogical.tunnel.dial";
}
