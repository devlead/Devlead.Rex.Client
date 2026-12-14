using System.Buffers;
using System.Collections.Concurrent;
using System.Net.WebSockets;

namespace Devlead.Rex.Client.Api;

/// <summary>
/// Talks to the Rex server's control API in-process, over a stream from an <see cref="IRexStreamConnector"/>.
/// </summary>
/// <remarks>
/// The wire protocol isn't documented by Rex; this follows what the rex CLI sends (API revisions 31 to 41):
/// an HTTP WebSocket upgrade to /api/control with subprotocol rex.control.v1, a hello/welcome handshake,
/// then JSON requests {type: request, id, method, payload} answered by {type: response, id, payload | error}.
/// </remarks>
public sealed partial class RexApiClient : IAsyncDisposable
{
    /// <summary>The revision this library spoke before it could negotiate one.</summary>
    [Obsolete("Use RexApiRevision.Oldest and RexApiRevision.Latest for what this library speaks, and ServerApiRevision for what a connection uses.")]
    public const int ApiRevision = RexApiRevision.Oldest;

    public const string Subprotocol = "rex.control.v1";
    public const string ControlPath = "/api/control";

    private readonly Stream stream;
    private readonly WebSocket socket;
    private readonly ConcurrentDictionary<string, TaskCompletionSource<JsonElement>> pending = new();
    private readonly SemaphoreSlim sendLock = new(1, 1);
    private readonly CancellationTokenSource disposed = new();
    private readonly ArrayBufferWriter<byte> received = new();
    private readonly TaskCompletionSource closed = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly Lock handlersGate = new();
    private Action<RexEvent>[] handlers = [];
    private Task? receiveLoop;
    private int nextId;

    private RexApiClient(Stream stream, WebSocket socket, RexEndpoint endpoint)
    {
        this.stream = stream;
        this.socket = socket;
        Endpoint = endpoint;
    }

    /// <summary>The ID the server gave this client.</summary>
    public string? ClientId { get; private set; }

    /// <summary>The server this client is connected to.</summary>
    public RexEndpoint Endpoint { get; }

    /// <summary>
    /// The token that resumes this client on a new connection after this one drops, as
    /// <see cref="RexConnectOptions.ReconnectToken"/>. Null if the server gave none.
    /// </summary>
    public string? ReconnectToken { get; private set; }

    /// <summary>Whether the connection resumed an earlier client, keeping its ID, attachments and blocks.</summary>
    public bool Resumed { get; private set; }

    /// <summary>The API revision the server answered with, which this connection uses.</summary>
    public int ServerApiRevision { get; private set; }

    /// <summary>The setting the connection was made with.</summary>
    public RexApiRevision Revision { get; private set; } = RexApiRevision.Default;

    /// <summary>Whether this connection's revision has <paramref name="feature"/>.</summary>
    public bool Supports(RexApiFeature feature) => ServerApiRevision >= feature.Revision;

    /// <exception cref="RexUnsupportedException">This connection's revision doesn't have <paramref name="feature"/>.</exception>
    internal void ThrowIfUnsupported(RexApiFeature feature) => RexUnsupportedException.ThrowIfUnsupported(feature, ServerApiRevision, Revision);

    /// <summary>Completes when the connection closes, whether the server closed it, it dropped, or it was disposed.</summary>
    public Task Closed => closed.Task;

    /// <summary>
    /// Connects to the server at <paramref name="endpoint"/> and completes the handshake.
    /// </summary>
    /// <exception cref="RexProtocolException">The server can't be reached, or answers with a revision <see cref="RexApiRevision.Default"/> doesn't accept.</exception>
    public static Task<RexApiClient> ConnectAsync(
        IRexStreamConnector connector,
        RexEndpoint endpoint,
        string clientName,
        string clientVersion,
        CancellationToken cancellationToken)
        => ConnectAsync(connector, endpoint, new RexConnectOptions(clientName, clientVersion), cancellationToken);

    /// <summary>
    /// Connects to the server at <paramref name="endpoint"/> and completes the handshake, resuming the client that
    /// <see cref="RexConnectOptions.ReconnectToken"/> names if the server still has it.
    /// </summary>
    /// <exception cref="RexProtocolException">The server can't be reached, or answers with a revision <see cref="RexConnectOptions.Revision"/> doesn't accept.</exception>
    public static async Task<RexApiClient> ConnectAsync(
        IRexStreamConnector connector,
        RexEndpoint endpoint,
        RexConnectOptions options,
        CancellationToken cancellationToken)
    {
        Stream? stream = null;
        try
        {
            stream = await connector.ConnectAsync(endpoint, cancellationToken);
            await UpgradeAsync(stream, endpoint, ControlPath, Subprotocol, cancellationToken);

            var socket = WebSocket.CreateFromStream(stream, new WebSocketCreationOptions
            {
                IsServer = false,
                SubProtocol = Subprotocol,
                KeepAliveInterval = TimeSpan.FromSeconds(30),
            });

            var client = new RexApiClient(stream, socket, endpoint);
            await client.HandshakeAsync(options, cancellationToken);
            return client;
        }
        catch (Exception ex) when (ex is not RexProtocolException && !cancellationToken.IsCancellationRequested)
        {
            await DisposeQuietlyAsync(stream);
            throw new RexProtocolException($"Failed to connect to {endpoint}: {ex.Message}", ex);
        }
        catch
        {
            await DisposeQuietlyAsync(stream);
            throw;
        }
    }

    public async ValueTask DisposeAsync()
    {
        try
        {
            if (socket.State == WebSocketState.Open)
            {
                using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(1));
                await socket.CloseOutputAsync(WebSocketCloseStatus.NormalClosure, null, timeout.Token);
            }
        }
        catch (Exception ex) when (ex is WebSocketException or OperationCanceledException or IOException)
        {
        }

        await disposed.CancelAsync();

        if (receiveLoop is not null)
        {
            await receiveLoop.ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        }

        socket.Dispose();
        await stream.DisposeAsync();
        sendLock.Dispose();
        disposed.Dispose();
    }

    private static async ValueTask DisposeQuietlyAsync(Stream? stream)
    {
        if (stream is not null)
        {
            await stream.DisposeAsync();
        }
    }
}
