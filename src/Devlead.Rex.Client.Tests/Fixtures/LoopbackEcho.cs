using System.Globalization;
using System.Net;
using System.Net.Sockets;

namespace Devlead.Rex.Client.Tests;

/// <summary>
/// A TCP echo service on a loopback port: greets with "hello", echoes each read as "echo:" and what it read until the
/// peer half-closes, then says "bye" and closes. A whole exchange shows both half-closes went through.
/// </summary>
public sealed class LoopbackEcho : IAsyncDisposable
{
    public const string Greeting = "hello\n";
    public const string Farewell = "bye\n";

    private readonly Socket listener;
    private readonly CancellationTokenSource stopping = new();
    private readonly Task accepting;

    public LoopbackEcho()
    {
        listener = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
        listener.Bind(new IPEndPoint(IPAddress.Loopback, 0));
        listener.Listen();
        Port = ((IPEndPoint)listener.LocalEndPoint!).Port;
        accepting = AcceptAsync();
    }

    public int Port { get; }

    /// <summary>The target of a forward to this service, as host:port.</summary>
    public string Target => string.Create(CultureInfo.InvariantCulture, $"127.0.0.1:{Port}");

    /// <summary>A loopback port nobody listens on.</summary>
    public static int UnusedPort()
    {
        using var probe = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
        probe.Bind(new IPEndPoint(IPAddress.Loopback, 0));
        return ((IPEndPoint)probe.LocalEndPoint!).Port;
    }

    /// <summary>Connects to a loopback port and makes an exchange.</summary>
    public static async Task<string> ExchangeAsync(int port, string line = "ping\n")
    {
        using var socket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
        await socket.ConnectAsync(new IPEndPoint(IPAddress.Loopback, port));
        return await ExchangeAsync(socket, line);
    }

    /// <summary>
    /// Sends <paramref name="line"/>, half-closes, and reads to the end. A reset reads as "reset" after what came before it.
    /// </summary>
    public static async Task<string> ExchangeAsync(Socket socket, string line = "ping\n")
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(30));
        var received = new StringBuilder();
        try
        {
            await socket.SendAsync(Encoding.ASCII.GetBytes(line), SocketFlags.None, timeout.Token);
            socket.Shutdown(SocketShutdown.Send);

            var buffer = new byte[4096];
            int read;
            while ((read = await socket.ReceiveAsync(buffer, SocketFlags.None, timeout.Token)) > 0)
            {
                received.Append(Encoding.ASCII.GetString(buffer, 0, read));
            }
        }
        catch (SocketException ex) when (ex.SocketErrorCode is SocketError.ConnectionReset or SocketError.ConnectionAborted or SocketError.Shutdown)
        {
            received.Append("reset");
        }

        return received.ToString();
    }

    public async ValueTask DisposeAsync()
    {
        await stopping.CancelAsync();
        listener.Close();
        await accepting.ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        stopping.Dispose();
    }

    private async Task AcceptAsync()
    {
        await Task.Yield();
        while (!stopping.IsCancellationRequested)
        {
            var socket = await listener.AcceptAsync(stopping.Token);
            _ = ServeAsync(socket);
        }
    }

    private async Task ServeAsync(Socket socket)
    {
        using (socket)
        {
            try
            {
                await socket.SendAsync(Encoding.ASCII.GetBytes(Greeting), SocketFlags.None, stopping.Token);
                var buffer = new byte[4096];
                int read;
                while ((read = await socket.ReceiveAsync(buffer, SocketFlags.None, stopping.Token)) > 0)
                {
                    await socket.SendAsync(Encoding.ASCII.GetBytes("echo:" + Encoding.ASCII.GetString(buffer, 0, read)), SocketFlags.None, stopping.Token);
                }

                await socket.SendAsync(Encoding.ASCII.GetBytes(Farewell), SocketFlags.None, stopping.Token);
                socket.Shutdown(SocketShutdown.Both);
            }
            catch (Exception ex) when (ex is SocketException or OperationCanceledException)
            {
            }
        }
    }
}
