namespace Devlead.Rex.Client.Api.Protocol;

/// <summary>
/// The options of a listen tunnel, which listens on the server and has its owner connect each connection onward, like
/// ssh -R.
/// </summary>
/// <param name="Address">The IP address to listen on. Defaults to 127.0.0.1.</param>
/// <param name="Port">The port to listen on; 0 picks a free one.</param>
/// <param name="Path">The Unix socket on the server to listen on, absolute or starting with ~/.</param>
/// <param name="SshAgent">True for the SSH agent of the session's terminals; the server picks the socket.</param>
/// <param name="ClientTarget">Where the owner connects to, for showing to people. Up to 255 bytes.</param>
public sealed record TunnelListenOptions(string? Address, int? Port, string? Path, bool? SshAgent, string? ClientTarget)
{
    public const string Flavor = "com.superlogical.tunnel.listen";
}
