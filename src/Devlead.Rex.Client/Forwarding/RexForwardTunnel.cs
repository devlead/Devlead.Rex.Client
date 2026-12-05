using Devlead.Rex.Client.Api.Protocol;

namespace Devlead.Rex.Client.Forwarding;

/// <summary>
/// How a forward becomes a tunnel block, and how a tunnel left behind is recognized as the same forward.
/// </summary>
/// <remarks>
/// Captured from rex forward new: -L creates com.superlogical.tunnel.dial with {host, port | path, client_address}, -R
/// com.superlogical.tunnel.listen with {address, port | path, client_target}, labelled fwd and the spec, such as
/// "fwd -L 127.0.0.1:47011:localhost:47001". A tunnel is the same forward when its info shows the same target or
/// address and the same client_address or client_target.
/// </remarks>
internal static class RexForwardTunnel
{
    public const string LabelPrefix = "fwd ";

    /// <summary>What the server is sent for * as a listen address.</summary>
    public const string AnyAddress = "0.0.0.0";

    /// <summary>The label of the block, from the spec with the address this side listens on.</summary>
    public static string Label(RexForward forward, RexSocketAddress? localListen)
        => LabelPrefix + forward switch
        {
            RexForward.Local local when localListen is not null => (local with { Listen = localListen }).Spec,
            RexForward.SshAgent => "ssh-agent",
            _ => forward.Spec,
        };

    /// <summary>The flavor and options of the block for <paramref name="forward"/>.</summary>
    public static (string Flavor, JsonElement Options) Options(RexForward forward, RexSocketAddress? localListen)
        => forward switch
        {
            RexForward.Local local => (TunnelDialOptions.Flavor, Serialize(local.Target switch
            {
                RexSocketAddress.Tcp tcp => new TunnelDialOptions(tcp.Host, tcp.Port, null, Wire(localListen ?? local.Listen)),
                RexSocketAddress.UnixSocket socket => new TunnelDialOptions(null, null, socket.Path, Wire(localListen ?? local.Listen)),
            })),
            RexForward.Remote remote => (TunnelListenOptions.Flavor, Serialize(remote.Listen switch
            {
                RexSocketAddress.Tcp tcp => new TunnelListenOptions(WireHost(tcp.Host), tcp.Port, null, null, remote.Target.ToString()),
                RexSocketAddress.UnixSocket socket => new TunnelListenOptions(null, null, socket.Path, null, remote.Target.ToString()),
            })),
            RexForward.SshAgent agent => (
                TunnelListenOptions.Flavor, Serialize(new TunnelListenOptions(null, null, null, true, agent.AgentPath))),
        };

    /// <summary>Whether a tunnel's info shows the same forward.</summary>
    public static bool Matches(RexForward forward, TunnelInfoResponse info)
        => forward switch
        {
            RexForward.Local local => info.Flavor == TunnelInfoResponse.Dial
                && (local.Target is RexSocketAddress.UnixSocket target
                    ? info.RequestedPath == target.Path
                    : info.Target == local.Target.ToString())
                && AddressMatches(local.Listen, info.ClientAddress),
            RexForward.Remote remote => info is { Flavor: TunnelInfoResponse.Listen, SshAgent: not true }
                && (remote.Listen is RexSocketAddress.UnixSocket listen
                    ? info.RequestedPath == listen.Path
                    : AddressMatches(remote.Listen, info.Address))
                && info.ClientTarget == remote.Target.ToString(),
            RexForward.SshAgent => info is { Flavor: TunnelInfoResponse.Listen, SshAgent: true },
        };

    /// <summary>
    /// Whether <paramref name="actual"/> is <paramref name="wanted"/>, where port 0 matches any port of the same host.
    /// </summary>
    public static bool AddressMatches(RexSocketAddress wanted, string? actual)
        => wanted switch
        {
            RexSocketAddress.UnixSocket socket => actual == socket.Path,
            RexSocketAddress.Tcp { Port: 0 } tcp => TryParseTcp(actual, out var parsed) && parsed.Host == WireHost(tcp.Host),
            RexSocketAddress.Tcp tcp => actual == Wire(tcp),
        };

    /// <summary>The address as the server is sent it and shows it, with * as 0.0.0.0.</summary>
    public static string Wire(RexSocketAddress address)
        => address is RexSocketAddress.Tcp tcp ? (tcp with { Host = WireHost(tcp.Host) }).ToString() : address.ToString();

    public static string WireHost(string host) => host == RexSocketAddress.EveryInterface ? AnyAddress : host;

    /// <summary>Reads host:port or [host]:port as the server shows addresses.</summary>
    public static bool TryParseTcp(string? value, out RexSocketAddress.Tcp address)
    {
        address = new RexSocketAddress.Tcp(string.Empty, 0);
        if (value is null)
        {
            return false;
        }

        var colon = value.LastIndexOf(':');
        if (colon <= 0 || !int.TryParse(value.AsSpan(colon + 1), NumberStyles.None, CultureInfo.InvariantCulture, out var port))
        {
            return false;
        }

        var host = value[..colon];
        if (host.Length > 2 && host[0] == '[' && host[^1] == ']')
        {
            host = host[1..^1];
        }

        address = new RexSocketAddress.Tcp(host, port);
        return true;
    }

    /// <summary>The address a tunnel's info shows: a socket path, or host:port.</summary>
    public static RexSocketAddress ParseAddress(string value)
        => !value.Contains('/', StringComparison.Ordinal) && TryParseTcp(value, out var tcp)
            ? tcp
            : new RexSocketAddress.UnixSocket(value);

    private static JsonElement Serialize(TunnelDialOptions options)
        => JsonSerializer.SerializeToElement(options, RexJsonContext.Default.TunnelDialOptions);

    private static JsonElement Serialize(TunnelListenOptions options)
        => JsonSerializer.SerializeToElement(options, RexJsonContext.Default.TunnelListenOptions);
}
