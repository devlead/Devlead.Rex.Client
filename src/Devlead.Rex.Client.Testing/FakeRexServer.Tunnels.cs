using System.Net;
using System.Net.Sockets;
using System.Net.WebSockets;
using System.Runtime.CompilerServices;
using System.Text.Json.Nodes;

namespace Devlead.Rex.Client.Testing;

public sealed partial class FakeRexServer
{
    /// <summary>The socket the SSH agent tunnel reports. The fake listens on a loopback port for it instead.</summary>
    public const string SshAgentSocket = "/run/user/1000/rex/ssh-agent.sock";

    // Which half-close of a tunnel's stream happened first: none yet, the client's, or the connection's on the server.
    private const int NoHalfClose = 0, ClientHalfClosed = 1, ConnectionHalfClosed = 2;

    /// <summary>The home directory ~/ stands for in a tunnel's socket path.</summary>
    public const string Home = "/home/fake";

    private const int ConnectionWaitSeconds = 30;
    private const string DataProviderCanceled = "data provider canceled";

    private readonly Dictionary<string, Tunnel> tunnels = [];
    private readonly Dictionary<string, PendingConnection> pendingConnections = [];
    private int lastConnection;

    /// <summary>The tunnel blocks still open, in creation order.</summary>
    public IReadOnlyList<FakeRexTunnel> Tunnels
    {
        get
        {
            lock (gate)
            {
                return [.. tunnels.Values.Select(tunnel => tunnel.ToFake())];
            }
        }
    }

    /// <summary>
    /// Opens a connection to a listen tunnel, as a program on the server would: through its loopback port, which for a
    /// Unix socket or the SSH agent stands in for the socket.
    /// </summary>
    /// <exception cref="InvalidOperationException">The block isn't a listen tunnel.</exception>
    public async Task<Socket> ConnectToTunnelAsync(string blockId, CancellationToken cancellationToken = default)
    {
        IPEndPoint endpoint;
        lock (gate)
        {
            endpoint = tunnels.TryGetValue(blockId, out var tunnel) && tunnel.Listener?.LocalEndPoint is IPEndPoint bound
                ? bound
                : throw new InvalidOperationException($"{blockId} isn't a listen tunnel.");
        }

        var socket = new Socket(endpoint.AddressFamily, SocketType.Stream, ProtocolType.Tcp);
        await socket.ConnectAsync(endpoint, cancellationToken);
        return socket;
    }

    private JsonElement? NewTunnel(SessionNewBlockRequest request, ControlConnection? caller)
    {
        var options = request.Options ?? JsonSerializer.SerializeToElement(new RexEmptyResponse(), RexJsonContext.Default.RexEmptyResponse);
        var blockId = NewId("block", ++lastBlock);
        var owner = caller is not null && caller.Client.Sessions.Contains(request.SessionId) ? caller.Client.Id : null;
        Tunnel tunnel;

        if (request.Flavor == TunnelDialOptions.Flavor)
        {
            var dial = options.Deserialize(RexJsonContext.Default.TunnelDialOptions)!;
            var target = (dial.Host, dial.Port, dial.Path) switch
            {
                ({ Length: > 0 } host, > 0 and <= 65535, null) => $"{host}:{dial.Port}",
                (null, null, { Length: > 0 } path) => CheckPath(path),
                _ => throw FakeRexException.BadRequest("a dial tunnel takes host and port, or path"),
            };
            tunnel = new Tunnel(request.SessionId, blockId, request.Label ?? string.Empty, TunnelInfoResponse.Dial, options)
            {
                Target = target,
                RequestedPath = dial.Path,
                ClientAddress = dial.ClientAddress,
            };
        }
        else
        {
            var listen = options.Deserialize(RexJsonContext.Default.TunnelListenOptions)!;
            if (listen.SshAgent is true ? listen.Address is not null || listen.Port is not null || listen.Path is not null
                : (listen.Port is null) == (listen.Path is null))
            {
                throw FakeRexException.BadRequest("a listen tunnel takes address and port, path, or ssh_agent alone");
            }

            if (listen.Path is not null)
            {
                CheckPath(listen.Path);
            }

            if (listen.Address is { } address && !IPAddress.TryParse(address, out _))
            {
                throw FakeRexException.BadRequest($"address {address} isn't an IP address");
            }

            // Every listen tunnel really listens, on loopback; a socket path or the agent only names it.
            var listener = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
            listener.Bind(new IPEndPoint(IPAddress.Loopback, listen.Path is null && listen.SshAgent is not true ? listen.Port ?? 0 : 0));
            listener.Listen();
            var port = ((IPEndPoint)listener.LocalEndPoint!).Port;

            tunnel = new Tunnel(request.SessionId, blockId, request.Label ?? string.Empty, TunnelInfoResponse.Listen, options)
            {
                Listener = listener,
                Address = listen.SshAgent is true ? SshAgentSocket
                    : listen.Path is { } path ? ExpandHome(path)
                    : string.Create(CultureInfo.InvariantCulture, $"{listen.Address ?? "127.0.0.1"}:{port}"),
                RequestedPath = listen.Path,
                SshAgent = listen.SshAgent,
                ClientTarget = listen.ClientTarget,
            };

            // A session has one SSH agent: the newest replaces the one before.
            if (listen.SshAgent is true)
            {
                foreach (var previous in tunnels.Values.Where(other => other.SessionId == request.SessionId && other.SshAgent is true).ToList())
                {
                    CloseTunnel(previous.BlockId);
                }
            }
        }

        tunnel.Owner = tunnel.LastOwner = owner;
        tunnels[blockId] = tunnel;
        if (tunnel.Listener is not null)
        {
            tunnel.AcceptLoop = AcceptAsync(tunnel);
        }

        PushOwnerChanged(tunnel, "create");
        return Write(new SessionNewBlockResponse(blockId), RexJsonContext.Default.SessionNewBlockResponse);
    }

    private JsonElement? ListSessionBlocks(SessionListBlocksRequest request, ControlConnection? caller)
    {
        CheckSession(request.SessionId);
        if (caller is not null && !caller.Client.Sessions.Contains(request.SessionId))
        {
            throw new FakeRexException("conflict", 409, $"stream is not attached to session {request.SessionId}");
        }

        var listed = new List<SessionListBlocksResponse.SessionBlock>();
        if (request.SessionId == SessionId)
        {
            listed.AddRange(blocks.Select(block => new SessionListBlocksResponse.SessionBlock(
                block.BlockId, block.Label, "com.superlogical.terminal", "com.superlogical.terminal.shell", "placed", null)));
        }

        return Write(
            new SessionListBlocksResponse(
            [
                .. listed,
                .. tunnels.Values
                    .Where(tunnel => tunnel.SessionId == request.SessionId)
                    .Select(tunnel => new SessionListBlocksResponse.SessionBlock(
                        tunnel.BlockId,
                        tunnel.Label,
                        TunnelDialOptions.Creator,
                        tunnel.Flavor == TunnelInfoResponse.Dial ? TunnelDialOptions.Flavor : TunnelListenOptions.Flavor,
                        "detached",
                        tunnel.Owner)),
            ]),
            RexJsonContext.Default.SessionListBlocksResponse);
    }

    private JsonElement? OwnBlocks(SessionOwnBlockRequest request, ControlConnection? caller)
    {
        CheckSession(request.SessionId);
        if (caller is null || !caller.Client.Sessions.Contains(request.SessionId))
        {
            throw new FakeRexException("conflict", 409, $"stream is not attached to session {request.SessionId}");
        }

        if (request.Mode != SessionOwnBlockRequest.Take)
        {
            throw FakeRexException.BadRequest($"the fake only takes blocks, not {request.Mode}");
        }

        var owned = new List<SessionOwnBlockResponse.OwnedBlock>();
        foreach (var blockId in request.BlockIds)
        {
            var tunnel = FindTunnel(request.SessionId, blockId);
            tunnel.Owner = tunnel.LastOwner = caller.Client.Id;
            PushOwnerChanged(tunnel, SessionOwnBlockRequest.Take);
            owned.Add(new(blockId, tunnel.Owner));
        }

        return Write(new SessionOwnBlockResponse(owned), RexJsonContext.Default.SessionOwnBlockResponse);
    }

    private JsonElement? TunnelInfo(TunnelInfoRequest request)
    {
        var tunnel = FindTunnel(request.SessionId, request.BlockId);
        return Write(
            new TunnelInfoResponse(
                tunnel.Flavor,
                tunnel.Target,
                tunnel.Address,
                tunnel.RequestedPath,
                tunnel.SshAgent,
                tunnel.ClientAddress,
                tunnel.ClientTarget,
                tunnel.LastOwner,
                tunnel.Connections),
            RexJsonContext.Default.TunnelInfoResponse);
    }

    private JsonElement? DataConnect(DataConnectRequest request, ControlConnection? caller)
    {
        if (fsBlocks.ContainsKey(request.BlockId))
        {
            throw FakeRexException.BadRequest("the fake opens an fs block's streams with upload_begin and download_begin");
        }

        var tunnel = FindTunnel(request.SessionId, request.BlockId);
        if (caller is null || !caller.Client.Sessions.Contains(request.SessionId) || tunnel.Owner != caller.Client.Id)
        {
            throw new FakeRexException("conflict", 409, $"only the owner of {request.BlockId} opens its streams");
        }

        Transfer transfer;
        if (tunnel.Flavor == TunnelInfoResponse.Dial)
        {
            transfer = request.DataRefId.StartsWith("conn:", StringComparison.Ordinal)
                ? new Transfer.TunnelDial(tunnel.BlockId, tunnel.Target!)
                : throw FakeRexException.BadRequest($"a dial tunnel's data ref starts with conn:, not {request.DataRefId}");
        }
        else
        {
            transfer = pendingConnections.Remove(request.DataRefId, out var pending) && pending.BlockId == tunnel.BlockId
                ? new Transfer.TunnelAccepted(tunnel.BlockId, tunnel.Address!, pending.Socket)
                : throw FakeRexException.NotFound("data ref", request.DataRefId);
            pending.Claimed.TrySetResult();
        }

        return Write(new DataConnectResponse(Issue(transfer), TicketLifetimeMs * 2), RexJsonContext.Default.DataConnectResponse);
    }

    /// <summary>Closes a tunnel, when <paramref name="blockId"/> is one, and tells the session.</summary>
    private bool CloseTunnel(string blockId, bool announce = true)
    {
        if (!tunnels.Remove(blockId, out var tunnel))
        {
            return false;
        }

        tunnel.Closing.Cancel();
        tunnel.Listener?.Close();
        if (announce)
        {
            PushSessionEvent(tunnel.SessionId, RexEvent.Session.BlockClosed, new JsonObject { ["block_id"] = blockId });
        }

        return true;
    }

    private Tunnel FindTunnel(string sessionId, string blockId)
        => tunnels.TryGetValue(blockId, out var tunnel) && tunnel.SessionId == sessionId
            ? tunnel
            : throw FakeRexException.NotFound("block", blockId);

    private void PushOwnerChanged(Tunnel tunnel, string reason)
        => PushSessionEvent(
            tunnel.SessionId,
            RexEvent.Session.BlockOwnerChanged,
            new JsonObject { ["block_id"] = tunnel.BlockId, ["owner"] = tunnel.Owner, ["reason"] = reason });

    /// <summary>
    /// Accepts connections to a listen tunnel: asks its owner to open each one with connection_requested, and closes
    /// those nobody opens in time.
    /// </summary>
    private async Task AcceptAsync(Tunnel tunnel)
    {
        await Task.Yield();
        try
        {
            while (true)
            {
                var socket = await tunnel.Listener!.AcceptAsync(tunnel.Closing.Token);
                PendingConnection pending;
                lock (gate)
                {
                    var dataRef = string.Create(CultureInfo.InvariantCulture, $"conn:FAKE{++lastConnection:D22}");
                    pending = new PendingConnection(tunnel.BlockId, socket);
                    pendingConnections[dataRef] = pending;
                    PushSessionEvent(tunnel.SessionId, "block_event", new JsonObject
                    {
                        ["block_id"] = tunnel.BlockId,
                        ["creator_name"] = TunnelDialOptions.Creator,
                        ["name"] = ConnectionRequestedEvent.Name,
                        ["payload"] = new JsonObject
                        {
                            ["ref"] = dataRef,
                            ["peer"] = socket.RemoteEndPoint?.ToString() ?? string.Empty,
                            ["client"] = tunnel.Owner,
                        },
                    });
                }

                _ = ExpireAsync(pending, tunnel.Closing.Token);
            }
        }
        catch (Exception ex) when (ex is OperationCanceledException or SocketException or ObjectDisposedException)
        {
            // The tunnel closed.
        }
    }

    private async Task ExpireAsync(PendingConnection pending, CancellationToken cancellationToken)
    {
        try
        {
            await pending.Claimed.Task.WaitAsync(TimeSpan.FromSeconds(ConnectionWaitSeconds), cancellationToken);
        }
        catch (Exception ex) when (ex is TimeoutException or OperationCanceledException)
        {
            lock (gate)
            {
                foreach (var key in pendingConnections.Where(entry => entry.Value == pending).Select(entry => entry.Key).ToList())
                {
                    pendingConnections.Remove(key);
                }
            }

            pending.Socket.Close();
        }
    }

    /// <summary>A -L connection: connects to the dial tunnel's target for real, or ends with 1001 when nobody listens.</summary>
    private async Task ServeDialAsync(WebSocket socket, Transfer.TunnelDial dial, CancellationToken cancellationToken)
    {
        var (host, port) = dial.Target.LastIndexOf(':') is > 0 and var colon
            && int.TryParse(dial.Target.AsSpan(colon + 1), CultureInfo.InvariantCulture, out var parsed)
                ? (dial.Target[..colon], parsed)
                : (dial.Target, 0);

        var connection = new Socket(SocketType.Stream, ProtocolType.Tcp);
        try
        {
            if (port == 0)
            {
                throw new SocketException((int)SocketError.ConnectionRefused);
            }

            await connection.ConnectAsync(host, port, cancellationToken);
        }
        catch (SocketException)
        {
            connection.Dispose();
            await EndAsync(socket, new FakeRexTransfer("tunnel", dial.Target, (int)WebSocketCloseStatus.EndpointUnavailable, DataProviderCanceled), DataProviderCanceled, cancellationToken);
            return;
        }

        await RelayAsync(socket, connection, dial.BlockId, dial.Target, cancellationToken);
    }

    private Task ServeAcceptedAsync(WebSocket socket, Transfer.TunnelAccepted accepted, CancellationToken cancellationToken)
        => RelayAsync(socket, accepted.Socket, accepted.BlockId, accepted.Address, cancellationToken);

    /// <summary>
    /// Relays a tunnel's stream and its connection on the server, as rex does: half-closes cross over, the side that
    /// half-closed last closes the stream with 1000, and a stream the client aborts resets the connection.
    /// </summary>
    private async Task RelayAsync(WebSocket socket, Socket connection, string blockId, string path, CancellationToken cancellationToken)
    {
        Count(blockId, +1);
        using var relay = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        var firstHalfClose = new StrongBox<int>(NoHalfClose);
        var up = ClientToConnectionAsync(socket, connection, firstHalfClose, relay.Token);
        var down = ConnectionToClientAsync(socket, connection, firstHalfClose, relay.Token);
        var status = (int)WebSocketCloseStatus.NormalClosure;
        string? problem = null;

        try
        {
            var first = await Task.WhenAny(up, down);
            if (first.IsFaulted || first.IsCanceled)
            {
                await first;
            }

            // The half-close that happened first decides who closes, not the task that finished first: a thread
            // preempted between a half-close and its task finishing lets the other side's answer finish first.
            if (Volatile.Read(ref firstHalfClose.Value) != ConnectionHalfClosed)
            {
                if (!await up)
                {
                    // The client closed or left without a half-close.
                    throw new WebSocketException("the client ended the stream");
                }

                await down;
                await socket.CloseAsync(WebSocketCloseStatus.NormalClosure, null, cancellationToken);
            }
            else
            {
                await down;
                if (await up)
                {
                    await DrainUntilCloseAsync(socket, cancellationToken);
                    await socket.CloseOutputAsync(WebSocketCloseStatus.NormalClosure, null, cancellationToken);
                }
            }

            connection.Close();
        }
        catch (Exception ex) when (ex is WebSocketException or SocketException or IOException or OperationCanceledException)
        {
            status = (int)WebSocketCloseStatus.EndpointUnavailable;
            problem = ex.Message;
            await relay.CancelAsync();
            await Task.WhenAll(up, down).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
            connection.LingerState = new LingerOption(enable: true, seconds: 0);
            connection.Close();
        }
        finally
        {
            Count(blockId, -1);
            lock (gate)
            {
                transfers.Add(new FakeRexTransfer("tunnel", path, status, problem));
            }
        }
    }

    /// <param name="socket">The tunnel's stream.</param>
    /// <param name="connection">The connection on the server.</param>
    /// <param name="firstHalfClose">Claimed at the client's half-close, before it's passed on, unless the connection's came first.</param>
    /// <param name="cancellationToken">Stops relaying.</param>
    /// <returns>True for the client's half-close, false when it closed instead.</returns>
    private static async Task<bool> ClientToConnectionAsync(
        WebSocket socket, Socket connection, StrongBox<int> firstHalfClose, CancellationToken cancellationToken)
    {
        await Task.Yield();
        var buffer = new byte[ChunkLength];
        var messageLength = 0;
        while (true)
        {
            var result = await socket.ReceiveAsync(buffer, cancellationToken);
            if (result.MessageType == WebSocketMessageType.Close)
            {
                return false;
            }

            for (var sent = 0; sent < result.Count;)
            {
                sent += await connection.SendAsync(buffer.AsMemory(sent, result.Count - sent), SocketFlags.None, cancellationToken);
            }

            messageLength += result.Count;
            if (result.EndOfMessage)
            {
                if (messageLength == 0)
                {
                    Interlocked.CompareExchange(ref firstHalfClose.Value, ClientHalfClosed, NoHalfClose);
                    connection.Shutdown(SocketShutdown.Send);
                    return true;
                }

                messageLength = 0;
            }
        }
    }

    /// <param name="socket">The tunnel's stream.</param>
    /// <param name="connection">The connection on the server.</param>
    /// <param name="firstHalfClose">Claimed at the connection's half-close, before it's passed on, unless the client's came first.</param>
    /// <param name="cancellationToken">Stops relaying.</param>
    private static async Task ConnectionToClientAsync(
        WebSocket socket, Socket connection, StrongBox<int> firstHalfClose, CancellationToken cancellationToken)
    {
        await Task.Yield();
        var buffer = new byte[ChunkLength];
        while (true)
        {
            var read = await connection.ReceiveAsync(buffer, SocketFlags.None, cancellationToken);
            if (read == 0)
            {
                Interlocked.CompareExchange(ref firstHalfClose.Value, ConnectionHalfClosed, NoHalfClose);
            }

            await socket.SendAsync(buffer.AsMemory(0, read), WebSocketMessageType.Binary, endOfMessage: true, cancellationToken);
            if (read == 0)
            {
                return;
            }
        }
    }

    private static async Task DrainUntilCloseAsync(WebSocket socket, CancellationToken cancellationToken)
    {
        var buffer = new byte[256];
        while ((await socket.ReceiveAsync(buffer, cancellationToken)).MessageType != WebSocketMessageType.Close)
        {
        }
    }

    private void Count(string blockId, int change)
    {
        lock (gate)
        {
            if (tunnels.TryGetValue(blockId, out var tunnel))
            {
                tunnel.Connections += change;
            }
        }
    }

    private static string CheckPath(string path)
        => path.StartsWith('/') || path.StartsWith("~/", StringComparison.Ordinal)
            ? path
            : throw FakeRexException.BadRequest($"path {path} must be absolute or start with ~/");

    private static string ExpandHome(string path) => path.StartsWith("~/", StringComparison.Ordinal) ? Home + path[1..] : path;

    /// <summary>A tunnel block and what it does.</summary>
    private sealed class Tunnel(string sessionId, string blockId, string label, string flavor, JsonElement options)
    {
        public string SessionId { get; } = sessionId;

        public string BlockId { get; } = blockId;

        public string Label { get; } = label;

        public string Flavor { get; } = flavor;

        public JsonElement Options { get; } = options.Clone();

        public string? Target { get; init; }

        public string? Address { get; init; }

        public string? RequestedPath { get; init; }

        public bool? SshAgent { get; init; }

        public string? ClientAddress { get; init; }

        public string? ClientTarget { get; init; }

        public string? Owner { get; set; }

        public string? LastOwner { get; set; }

        public int Connections { get; set; }

        public Socket? Listener { get; init; }

        public Task? AcceptLoop { get; set; }

        public CancellationTokenSource Closing { get; } = new();

        public FakeRexTunnel ToFake()
            => new(BlockId, SessionId, Label, Flavor, Target, Address, Owner, Options.GetRawText());
    }

    /// <summary>A connection a listen tunnel accepted, waiting for its owner to open it.</summary>
    private sealed class PendingConnection(string blockId, Socket socket)
    {
        public string BlockId { get; } = blockId;

        public Socket Socket { get; } = socket;

        public TaskCompletionSource Claimed { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
    }
}
