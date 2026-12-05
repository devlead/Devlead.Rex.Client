using System.Diagnostics.CodeAnalysis;

namespace Devlead.Rex.Client.Api;

/// <summary>
/// A Rex server address that <see cref="RexApiClient"/> can connect to: the local server, as REX_SERVER gives it,
/// or another host over HTTPS, as rex hosts lists it.
/// </summary>
public closed record RexEndpoint
{
    private const string PipePrefix = "npipe:////./pipe/";
    private const string UnixPrefix = "unix://";
    private const string HttpsPrefix = "https://";
    private const int HttpsPort = 443;

    /// <summary>A Windows named pipe, which is how a Rex server on Windows listens.</summary>
    public sealed record NamedPipe(string Name) : RexEndpoint;

    /// <summary>A Unix socket, which is how a Rex server on Linux, macOS or FreeBSD listens.</summary>
    public sealed record UnixSocket(string Path) : RexEndpoint;

    /// <summary>
    /// Another host's server over HTTPS, such as one on a Tailscale name. Its server knows the caller by their
    /// Tailscale identity, so the connection sends no credentials.
    /// </summary>
    public sealed record Https(string Host, int Port = HttpsPort) : RexEndpoint;

    /// <summary>The transport's name, for logs and messages.</summary>
    public string DisplayName => this switch
    {
        NamedPipe => "named pipe",
        UnixSocket => "Unix socket",
        Https => "HTTPS",
    };

    /// <summary>The Host header of the HTTP upgrade. A local server ignores it; a proxy in front of a host routes on it.</summary>
    internal string HostHeader => this switch
    {
        Https { Port: HttpsPort } https => https.Host,
        Https https => string.Create(CultureInfo.InvariantCulture, $"{https.Host}:{https.Port}"),
        NamedPipe or UnixSocket => "rex",
    };

    /// <summary>
    /// Parses npipe:////./pipe/NAME, unix:///path/to/server.sock, a bare absolute socket path, https://host[:port],
    /// or a bare host name with a dot, such as a host's Tailscale name. Other addresses, such as ssh://, return false.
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
            ['/', _, ..] => new UnixSocket(value),
            _ when value.StartsWith(HttpsPrefix, StringComparison.OrdinalIgnoreCase) => ParseHttps(value),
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

    public sealed override string ToString() => this switch
    {
        NamedPipe pipe => PipePrefix + pipe.Name,
        UnixSocket socket => UnixPrefix + socket.Path,
        Https => HttpsPrefix + HostHeader,
    };
}
