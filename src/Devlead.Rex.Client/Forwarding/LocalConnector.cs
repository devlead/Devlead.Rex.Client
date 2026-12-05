using System.Net;
using System.Net.Sockets;

namespace Devlead.Rex.Client.Forwarding;

/// <summary>
/// Connects to the target of a -R or SSH agent forward on this machine.
/// </summary>
internal static class LocalConnector
{
    /// <exception cref="SocketException">Nothing listens there.</exception>
    public static async Task<Socket> ConnectAsync(RexSocketAddress target, CancellationToken cancellationToken)
    {
        Socket socket;
        EndPoint endpoint;
        switch (target)
        {
            case RexSocketAddress.UnixSocket unix:
                socket = new Socket(AddressFamily.Unix, SocketType.Stream, ProtocolType.Unspecified);
                endpoint = new UnixDomainSocketEndPoint(unix.Path);
                break;
            case RexSocketAddress.Tcp tcp when IPAddress.TryParse(tcp.Host, out var ip):
                socket = new Socket(ip.AddressFamily, SocketType.Stream, ProtocolType.Tcp);
                endpoint = new IPEndPoint(ip, tcp.Port);
                break;
            case RexSocketAddress.Tcp tcp:
                socket = new Socket(SocketType.Stream, ProtocolType.Tcp);
                endpoint = new DnsEndPoint(tcp.Host, tcp.Port);
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(target));
        }

        try
        {
            await socket.ConnectAsync(endpoint, cancellationToken);
            return socket;
        }
        catch
        {
            socket.Dispose();
            throw;
        }
    }
}
