using System.Net;
using System.Net.Sockets;

namespace Devlead.Rex.Client.Forwarding;

/// <summary>
/// The listening end of a -L forward on this machine: a TCP port, or a Unix socket.
/// </summary>
/// <remarks>
/// A Unix socket gets the same care rex gives its own: missing directories are created for this user only, a stale
/// socket nobody listens on is replaced, one in use is an error, the socket is readable and writable by this user only,
/// and it's removed on close.
/// </remarks>
internal sealed class LocalListener : IDisposable
{
    private readonly Socket socket;
    private readonly string? socketPath;

    private LocalListener(Socket socket, RexSocketAddress address, string? socketPath)
    {
        this.socket = socket;
        this.socketPath = socketPath;
        Address = address;
    }

    /// <summary>Where it listens, with a picked port filled in.</summary>
    public RexSocketAddress Address { get; }

    /// <exception cref="RexForwardException">The address can't be listened on.</exception>
    public static async Task<LocalListener> ListenAsync(RexSocketAddress address, CancellationToken cancellationToken)
    {
        try
        {
            return address switch
            {
                RexSocketAddress.Tcp tcp => await ListenTcpAsync(tcp, cancellationToken),
                RexSocketAddress.UnixSocket unix => await ListenUnixAsync(unix.Path, cancellationToken),
            };
        }
        catch (Exception ex) when (ex is SocketException or IOException or UnauthorizedAccessException or ArgumentException)
        {
            throw new RexForwardException($"Can't listen on {address}: {ex.Message}", ex);
        }
    }

    public ValueTask<Socket> AcceptAsync(CancellationToken cancellationToken) => socket.AcceptAsync(cancellationToken);

    public void Dispose()
    {
        socket.Close();
        if (socketPath is not null)
        {
            try
            {
                File.Delete(socketPath);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
            }
        }
    }

    private static async Task<LocalListener> ListenTcpAsync(RexSocketAddress.Tcp tcp, CancellationToken cancellationToken)
    {
        IPAddress ip;
        if (tcp.Host == RexSocketAddress.EveryInterface)
        {
            ip = IPAddress.Any;
        }
        else if (!IPAddress.TryParse(tcp.Host, out ip!))
        {
            var addresses = await Dns.GetHostAddressesAsync(tcp.Host, cancellationToken);
            ip = addresses.FirstOrDefault(IPAddress.IsLoopback) ?? addresses.FirstOrDefault()
                ?? throw new SocketException((int)SocketError.HostNotFound);
        }

        var socket = new Socket(ip.AddressFamily, SocketType.Stream, ProtocolType.Tcp);
        try
        {
            socket.Bind(new IPEndPoint(ip, tcp.Port));
            socket.Listen();
            var port = ((IPEndPoint)socket.LocalEndPoint!).Port;
            return new LocalListener(socket, tcp with { Port = port }, socketPath: null);
        }
        catch
        {
            socket.Dispose();
            throw;
        }
    }

    private static async Task<LocalListener> ListenUnixAsync(string path, CancellationToken cancellationToken)
    {
        if (OperatingSystem.IsWindows())
        {
            throw new RexForwardException($"Unix socket \"{path}\" can't be used on a machine that runs Windows.");
        }

        var endpoint = new UnixDomainSocketEndPoint(path);
        if (Path.GetDirectoryName(path) is { Length: > 0 } directory && !Directory.Exists(directory))
        {
            Directory.CreateDirectory(directory, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        }

        if (File.Exists(path))
        {
            if (await InUseAsync(endpoint, cancellationToken))
            {
                throw new RexForwardException($"Unix socket \"{path}\" is in use.");
            }

            File.Delete(path);
        }

        var socket = new Socket(AddressFamily.Unix, SocketType.Stream, ProtocolType.Unspecified);
        try
        {
            socket.Bind(endpoint);
            File.SetUnixFileMode(path, UnixFileMode.UserRead | UnixFileMode.UserWrite);
            socket.Listen();
            return new LocalListener(socket, new RexSocketAddress.UnixSocket(path), path);
        }
        catch
        {
            socket.Dispose();
            throw;
        }
    }

    private static async Task<bool> InUseAsync(UnixDomainSocketEndPoint endpoint, CancellationToken cancellationToken)
    {
        using var probe = new Socket(AddressFamily.Unix, SocketType.Stream, ProtocolType.Unspecified);
        try
        {
            await probe.ConnectAsync(endpoint, cancellationToken);
            return true;
        }
        catch (SocketException)
        {
            return false;
        }
    }
}
