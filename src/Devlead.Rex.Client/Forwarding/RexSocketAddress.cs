namespace Devlead.Rex.Client.Forwarding;

/// <summary>
/// One end of a forward: a TCP host and port, or the path of a Unix socket.
/// </summary>
public closed record RexSocketAddress
{
    /// <summary>The address that listens on every interface, written * in a forward.</summary>
    public const string EveryInterface = "*";

    /// <summary>A TCP address. A listening end takes an IP address or *, and port 0 picks a free port.</summary>
    /// <param name="Host">A name or IP address.</param>
    /// <param name="Port">The port, from 0 to 65535.</param>
    public sealed record Tcp(string Host, int Port) : RexSocketAddress
    {
        /// <summary>host:port, with an IPv6 address in brackets.</summary>
        public override string ToString()
            => Host.Contains(':', StringComparison.Ordinal)
                ? string.Create(CultureInfo.InvariantCulture, $"[{Host}]:{Port}")
                : string.Create(CultureInfo.InvariantCulture, $"{Host}:{Port}");
    }

    /// <summary>A Unix socket.</summary>
    /// <param name="Path">On this machine, a full path. On the server, absolute or starting with ~/.</param>
    public sealed record UnixSocket(string Path) : RexSocketAddress
    {
        public override string ToString() => Path;
    }
}
