using System.IO.Pipes;
using System.Net.Security;
using System.Net.Sockets;
using System.Security.Principal;

namespace Devlead.Rex.Client.Api;

/// <summary>
/// Connects to a Rex server's named pipe on Windows, its Unix socket elsewhere, another host over HTTPS, or a server on
/// the loopback over plain HTTP.
/// </summary>
public sealed class RexStreamConnector : IRexStreamConnector
{
    private static readonly TimeSpan ConnectTimeout = TimeSpan.FromSeconds(3);

    // Another host is across the network, and may need a moment to wake up its Tailscale connection.
    private static readonly TimeSpan HttpsConnectTimeout = TimeSpan.FromSeconds(15);

    public async ValueTask<Stream> ConnectAsync(RexEndpoint endpoint, CancellationToken cancellationToken)
        => endpoint switch
        {
            RexEndpoint.NamedPipe pipe when OperatingSystem.IsWindows() => await ConnectPipeAsync(pipe, cancellationToken),
            RexEndpoint.NamedPipe => throw new RexProtocolException($"Rex named pipes need Windows: {endpoint}"),
            RexEndpoint.UnixSocket socket => await ConnectSocketAsync(socket, cancellationToken),
            RexEndpoint.Https https => await ConnectTcpAsync(https.Host, https.Port, HttpsConnectTimeout, https.Host, cancellationToken),
            RexEndpoint.Http http => await ConnectTcpAsync(http.Host, http.Port, ConnectTimeout, tlsHost: null, cancellationToken),
        };

    // tlsHost is the name to check the server's certificate against, or null for plain HTTP.
    private static async Task<Stream> ConnectTcpAsync(
        string host, int port, TimeSpan connectTimeout, string? tlsHost, CancellationToken cancellationToken)
    {
        var tcp = new TcpClient { NoDelay = true };
        try
        {
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeout.CancelAfter(connectTimeout);
            try
            {
                await tcp.ConnectAsync(host, port, timeout.Token);
                if (tlsHost is null)
                {
                    return tcp.GetStream();
                }

                // A host on Tailscale has a public certificate for its name, so the default validation applies.
                var tls = new SslStream(tcp.GetStream(), leaveInnerStreamOpen: false);
                await tls.AuthenticateAsClientAsync(new SslClientAuthenticationOptions { TargetHost = tlsHost }, timeout.Token);
                return tls;
            }
            catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                throw new TimeoutException($"No answer within {connectTimeout.TotalSeconds:0} seconds.");
            }
        }
        catch
        {
            tcp.Dispose();
            throw;
        }
    }

    private static async Task<Stream> ConnectPipeAsync(RexEndpoint.NamedPipe endpoint, CancellationToken cancellationToken)
    {
        // The server identifies callers by their Windows identity, which needs at least Identification.
        var pipe = new NamedPipeClientStream(
            ".", endpoint.Name, PipeDirection.InOut, PipeOptions.Asynchronous, TokenImpersonationLevel.Identification);
        try
        {
            await pipe.ConnectAsync(ConnectTimeout, cancellationToken);
            return pipe;
        }
        catch
        {
            await pipe.DisposeAsync();
            throw;
        }
    }

    private static async Task<Stream> ConnectSocketAsync(RexEndpoint.UnixSocket endpoint, CancellationToken cancellationToken)
    {
        // The server identifies callers on a Unix socket by its peer credentials, so there's nothing to send for that.
        var socket = new Socket(AddressFamily.Unix, SocketType.Stream, ProtocolType.Unspecified);
        try
        {
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeout.CancelAfter(ConnectTimeout);
            try
            {
                await socket.ConnectAsync(new UnixDomainSocketEndPoint(endpoint.Path), timeout.Token);
            }
            catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                throw new TimeoutException($"No answer within {ConnectTimeout.TotalSeconds:0} seconds.");
            }

            return new NetworkStream(socket, ownsSocket: true);
        }
        catch
        {
            socket.Dispose();
            throw;
        }
    }
}
