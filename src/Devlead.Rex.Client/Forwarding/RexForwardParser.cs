namespace Devlead.Rex.Client.Forwarding;

/// <summary>
/// Reads [bind_address:]port:host:hostport forwards as rex forward new does.
/// </summary>
/// <remarks>
/// An end with a / in it is a Unix socket path, which takes the place of bind_address:port or host:hostport. A path
/// can't hold a colon. The bind address defaults to 127.0.0.1, * listens on every interface, and port 0 picks a free
/// port. An IPv6 address goes in brackets. A path on this machine has ~/ expanded and is made full; a path on the
/// server must be absolute or start with ~/, which the server expands. This machine refuses its own Unix sockets on
/// Windows, as rex does.
/// </remarks>
internal static class RexForwardParser
{
    public const string DefaultBindAddress = "127.0.0.1";

    public static (RexSocketAddress Listen, RexSocketAddress Target) Parse(string value, bool listenIsLocal)
    {
        ArgumentNullException.ThrowIfNull(value);

        var parts = Split(value);
        var targetIsPath = parts.Count > 0 && IsPath(parts[^1]);
        var targetCount = targetIsPath ? 1 : 2;
        var listenParts = parts.Count - targetCount;

        if (listenParts is < 1 or > 2)
        {
            throw Malformed(value);
        }

        RexSocketAddress target = targetIsPath
            ? Socket(parts[^1], local: !listenIsLocal, value)
            : new RexSocketAddress.Tcp(Host(parts[^2], value), Port(parts[^1], allowZero: false, value));

        RexSocketAddress listen = (listenParts, IsPath(parts[0])) switch
        {
            (1, true) => Socket(parts[0], local: listenIsLocal, value),
            (1, false) => new RexSocketAddress.Tcp(DefaultBindAddress, Port(parts[0], allowZero: true, value)),
            (_, false) when !IsPath(parts[1]) => new RexSocketAddress.Tcp(Host(parts[0], value), Port(parts[1], allowZero: true, value)),
            _ => throw Malformed(value),
        };

        return (listen, target);
    }

    /// <summary>A path on this machine, with ~/ expanded and made full.</summary>
    /// <exception cref="FormatException">This machine runs Windows.</exception>
    public static string LocalPath(string path)
    {
        if (OperatingSystem.IsWindows())
        {
            throw new FormatException($"Unix socket \"{path}\" can't be used on a machine that runs Windows.");
        }

        if (path == "~" || path.StartsWith("~/", StringComparison.Ordinal))
        {
            path = System.IO.Path.Join(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), path[1..]);
        }

        return System.IO.Path.GetFullPath(path);
    }

    private static RexSocketAddress.UnixSocket Socket(string path, bool local, string value)
    {
        if (local)
        {
            return new RexSocketAddress.UnixSocket(LocalPath(path));
        }

        return path.StartsWith('/') || path.StartsWith("~/", StringComparison.Ordinal)
            ? new RexSocketAddress.UnixSocket(path)
            : throw new FormatException($"Unix socket \"{path}\" in forward \"{value}\" must be an absolute path or start with ~/ on the server.");
    }

    private static bool IsPath(string part) => part.Contains('/', StringComparison.Ordinal) || part == "~";

    private static string Host(string part, string value)
        => part.Length > 0 ? part : throw Malformed(value);

    private static int Port(string part, bool allowZero, string value)
        => int.TryParse(part, NumberStyles.None, CultureInfo.InvariantCulture, out var port)
            && port <= 65535 && (allowZero || port > 0)
                ? port
                : throw new FormatException($"\"{part}\" in forward \"{value}\" isn't a valid port.");

    /// <summary>Splits on colons outside brackets, and drops the brackets around an IPv6 address.</summary>
    private static List<string> Split(string value)
    {
        var parts = new List<string>();
        var current = new StringBuilder();
        var bracketed = false;

        for (var i = 0; i < value.Length; i++)
        {
            var c = value[i];
            switch (c)
            {
                case '[' when current.Length == 0 && !bracketed:
                    bracketed = true;
                    break;
                case ']' when bracketed && (i + 1 == value.Length || value[i + 1] == ':'):
                    bracketed = false;
                    break;
                case ':' when !bracketed:
                    parts.Add(current.ToString());
                    current.Clear();
                    break;
                default:
                    current.Append(c);
                    break;
            }
        }

        if (bracketed)
        {
            throw Malformed(value);
        }

        parts.Add(current.ToString());
        return parts;
    }

    private static FormatException Malformed(string value)
        => new($"Forward \"{value}\" isn't [bind_address:]port:host:hostport, with a Unix socket path in place of either end.");
}
