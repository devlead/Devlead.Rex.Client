using System.Diagnostics.CodeAnalysis;
using System.Net;

namespace Devlead.Rex.Client.Api;

/// <summary>
/// A Rex server address that <see cref="RexApiClient"/> can connect to: the local server, as REX_SERVER gives it,
/// another host over HTTPS, as rex hosts lists it, or a server on this machine's loopback over plain HTTP, such as one
/// in a container.
/// </summary>
public closed record RexEndpoint
{
    private const string PipePrefix = "npipe:////./pipe/";
    private const string UnixPrefix = "unix://";

    // unix:/path/to/server.sock, with one slash, which Rex accepts since 1.1.0-preview.4.
    private const string UnixShortPrefix = "unix:";
    private const string HttpsPrefix = "https://";
    private const string HttpPrefix = "http://";
    private const int HttpsPort = 443;

    /// <summary>
    /// The port an http:// address without one means: the port Rex documents for a plain HTTP listener. The rex CLI tries
    /// port 80 first, then this one.
    /// </summary>
    public const int RexHttpPort = 7297;

    /// <summary>A Windows named pipe, which is how a Rex server on Windows listens.</summary>
    public sealed record NamedPipe(string Name) : RexEndpoint;

    /// <summary>A Unix socket, which is how a Rex server on Linux, macOS or FreeBSD listens.</summary>
    public sealed record UnixSocket(string Path) : RexEndpoint;

    /// <summary>
    /// Another host's server over HTTPS, such as one on a Tailscale name. Its server knows the caller by their
    /// Tailscale identity, so the connection sends no credentials.
    /// </summary>
    public sealed record Https(string Host, int Port = HttpsPort) : RexEndpoint;

    /// <summary>
    /// A server on this machine's loopback over plain HTTP, such as one in a container whose port is published to
    /// 127.0.0.1. Such a server runs with --allow-anonymous and lets every caller in with full access, so
    /// <see cref="TryParse"/> takes only loopback addresses: anything else would send the connection over the network
    /// in the clear, to a server anyone there can use.
    /// </summary>
    public sealed record Http(string Host, int Port = RexHttpPort) : RexEndpoint;

    /// <summary>The transport's name, for logs and messages.</summary>
    public string DisplayName => this switch
    {
        NamedPipe => "named pipe",
        UnixSocket => "Unix socket",
        Https => "HTTPS",
        Http => "HTTP",
    };

    /// <summary>The Host header of the HTTP upgrade. A local server ignores it; a proxy in front of a host routes on it.</summary>
    internal string HostHeader => this switch
    {
        Https { Port: HttpsPort } https => https.Host,
        Https https => string.Create(CultureInfo.InvariantCulture, $"{https.Host}:{https.Port}"),
        Http http => string.Create(CultureInfo.InvariantCulture, $"{(http.Host.Contains(':', StringComparison.Ordinal) ? $"[{http.Host}]" : http.Host)}:{http.Port}"),
        NamedPipe or UnixSocket => "rex",
    };

    /// <summary>
    /// Parses npipe:////./pipe/NAME, unix:///path/to/server.sock or unix:/path/to/server.sock, a bare absolute socket
    /// path, https://host[:port],
    /// http://host[:port] when the host is a loopback address or localhost, or a bare host name with a dot, such as a
    /// host's Tailscale name. Other addresses, such as ssh:// or http:// to another machine, return false, so callers
    /// go through the rex CLI instead.
    /// </summary>
    public static bool TryParse(string? value, [NotNullWhen(true)] out RexEndpoint? endpoint)
    {
        endpoint = value switch
        {
            null => null,
            _ when value.StartsWith(PipePrefix, StringComparison.OrdinalIgnoreCase) && value.Length > PipePrefix.Length
                => new NamedPipe(value[PipePrefix.Length..]),
            _ when value.StartsWith(UnixPrefix, StringComparison.OrdinalIgnoreCase) && value[UnixPrefix.Length..] is ['/', _, ..] path
                => new UnixSocket(path),
            _ when value.StartsWith(UnixShortPrefix, StringComparison.OrdinalIgnoreCase) && value[UnixShortPrefix.Length..] is ['/', not '/', ..] path
                => new UnixSocket(path),
            ['/', _, ..] => new UnixSocket(value),
            _ when value.StartsWith(HttpsPrefix, StringComparison.OrdinalIgnoreCase) => ParseHttps(value),
            _ when value.StartsWith(HttpPrefix, StringComparison.OrdinalIgnoreCase) => ParseLoopbackHttp(value),
            _ when !value.Contains("://", StringComparison.Ordinal) && value.Contains('.', StringComparison.Ordinal)
                => ParseHttps(HttpsPrefix + value),
            _ => null,
        };

        return endpoint is not null;
    }

    private static Https? ParseHttps(string value)
        => Uri.TryCreate(value, UriKind.Absolute, out var uri) && uri.Scheme == Uri.UriSchemeHttps
            && uri.AbsolutePath == "/" && uri.Query.Length == 0 && uri.UserInfo.Length == 0 && uri.Host.Length > 0
            ? new Https(uri.IdnHost, uri.Port)
            : null;

    private static Http? ParseLoopbackHttp(string value)
        => Uri.TryCreate(value, UriKind.Absolute, out var uri) && uri.Scheme == Uri.UriSchemeHttp
            && uri.AbsolutePath == "/" && uri.Query.Length == 0 && uri.UserInfo.Length == 0 && IsLoopback(uri)
            ? new Http(uri.Host.Trim('[', ']'), uri.IsDefaultPort ? RexHttpPort : uri.Port)
            : null;

    private static bool IsLoopback(Uri uri)
        => uri.HostNameType switch
        {
            UriHostNameType.IPv4 or UriHostNameType.IPv6
                => IPAddress.TryParse(uri.Host.Trim('[', ']'), out var address) && IPAddress.IsLoopback(address),
            UriHostNameType.Dns => string.Equals(uri.Host, "localhost", StringComparison.OrdinalIgnoreCase),
            _ => false,
        };

    public sealed override string ToString() => this switch
    {
        NamedPipe pipe => PipePrefix + pipe.Name,
        UnixSocket socket => UnixPrefix + socket.Path,
        Https => HttpsPrefix + HostHeader,
        Http => HttpPrefix + HostHeader,
    };
}
