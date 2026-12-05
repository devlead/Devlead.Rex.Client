using System.Collections.Concurrent;
using System.Threading.Channels;
using Devlead.Rex.Client.Api;
using Devlead.Rex.Client.Api.Protocol;

namespace Devlead.Rex.Client.Forwarding;

/// <summary>
/// Forwards that run through a Rex server, until disposed. Disposing closes their blocks and local listeners.
/// </summary>
/// <remarks>
/// Like rex forward new, a run keeps its forwards through a dropped connection: it reconnects with backoff and resumes
/// its client with the reconnect token, so the blocks stay its own; if the server no longer has the client, it attaches
/// again and takes its blocks back. A forward whose block is closed on the server (rex forward close) or taken over by
/// another client stops, and the run completes when none are left. A destroyed session faults the run.
/// </remarks>
public sealed partial class RexForwardRun : IAsyncDisposable
{
    private static readonly TimeSpan CloseTimeout = TimeSpan.FromSeconds(5);

    private readonly IRexStreamConnector connector;
    private readonly RexConnectOptions identity;
    private readonly TimeProvider time;
    private readonly ILogger logger;
    private readonly CancellationTokenSource stopping = new();
    private readonly TaskCompletionSource completion = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly Channel<RexEvent> events = Channel.CreateUnbounded<RexEvent>(new UnboundedChannelOptions { SingleReader = true });
    private readonly ConcurrentDictionary<string, RunningForward> running = new(StringComparer.Ordinal);
    private readonly ConcurrentDictionary<Task, byte> connections = new();
    private readonly List<RexStartedForward> started = [];
    private RexApiClient api;
    private IDisposable subscription;
    private TaskCompletionSource<RexApiClient> ready = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private Task? loop;
    private int reconnects;
    private int disposed;

    private RexForwardRun(
        RexApiClient api,
        string sessionId,
        IRexStreamConnector connector,
        RexConnectOptions identity,
        TimeProvider time,
        ILogger logger)
    {
        this.api = api;
        this.connector = connector;
        this.identity = identity;
        this.time = time;
        this.logger = logger;
        SessionId = sessionId;
        subscription = api.Subscribe(OnEvent);
        ready.SetResult(api);
    }

    /// <summary>The session that holds the forwards' blocks.</summary>
    public string SessionId { get; }

    /// <summary>The forwards as they started, with the addresses they listen on.</summary>
    public IReadOnlyList<RexStartedForward> Forwards => started;

    /// <summary>
    /// Completes when every forward has stopped because its block was closed or taken over, or when the run is disposed.
    /// Faults with <see cref="RexForwardException"/> when the session is destroyed.
    /// </summary>
    public Task Completion => completion.Task;

    /// <summary>How many times the run has reconnected after its connection dropped.</summary>
    internal int Reconnects => Volatile.Read(ref reconnects);

    /// <summary>The client ID the run connects as now.</summary>
    internal string? ClientId => api.ClientId;

    /// <summary>Starts <paramref name="forwards"/> on a connected client, which the run owns from here on.</summary>
    internal static async Task<RexForwardRun> StartAsync(
        RexApiClient api,
        string sessionId,
        IReadOnlyList<RexForward> forwards,
        IRexStreamConnector connector,
        RexConnectOptions identity,
        TimeProvider time,
        ILogger logger,
        CancellationToken cancellationToken)
    {
        var run = new RexForwardRun(api, sessionId, connector, identity, time, logger);
        try
        {
            // Attaching makes this client the owner of the blocks it creates or takes, which their streams need.
            await api.CallAsync(new SessionAttachRequest(sessionId), cancellationToken);
            var tunnels = await TunnelBlock.ListAsync(api, sessionId, cancellationToken);
            var taken = new HashSet<string>(StringComparer.Ordinal);

            foreach (var forward in forwards)
            {
                var forwarding = await run.StartForwardAsync(forward, tunnels, taken, cancellationToken);
                run.running[forwarding.BlockId] = forwarding;
                run.started.Add(forwarding.Started);
                run.LogStarted(forwarding.Started.Forward.Spec, forwarding.BlockId, forwarding.Started.Listen, forwarding.Started.TookOver);
            }
        }
        catch (RexApiException ex)
        {
            await run.DisposeAsync();
            throw new RexForwardException($"The Rex server at {api.Endpoint} refused the forwards: {ex.Message}", ex);
        }
        catch
        {
            await run.DisposeAsync();
            throw;
        }

        foreach (var forwarding in run.running.Values.Where(forwarding => forwarding.Listener is not null))
        {
            forwarding.AcceptLoop = run.AcceptAsync(forwarding);
        }

        run.loop = run.RunAsync();
        return run;
    }

    public async ValueTask DisposeAsync()
    {
        if (Interlocked.Exchange(ref disposed, 1) == 1)
        {
            return;
        }

        await stopping.CancelAsync();
        if (loop is not null)
        {
            await loop.ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        }

        var current = api;
        using (var timeout = new CancellationTokenSource(CloseTimeout))
        {
            foreach (var forwarding in running.Values)
            {
                forwarding.Stop();
                if (!current.Closed.IsCompleted)
                {
                    await QuietlyAsync(current.CallAsync(new BlockCloseRequest(SessionId, forwarding.BlockId), timeout.Token));
                }
            }
        }

        await Task.WhenAll(
                running.Values.Select(forwarding => forwarding.AcceptLoop ?? Task.CompletedTask).Concat(connections.Keys))
            .ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);

        foreach (var forwarding in running.Values)
        {
            forwarding.Dispose();
        }

        running.Clear();
        subscription.Dispose();
        await current.DisposeAsync();
        completion.TrySetResult();
        stopping.Dispose();
    }

    /// <summary>Creates the block for <paramref name="forward"/>, or takes over the one this machine left behind.</summary>
    private async Task<RunningForward> StartForwardAsync(
        RexForward forward, IReadOnlyList<TunnelBlock> tunnels, HashSet<string> taken, CancellationToken cancellationToken)
    {
        var leftBehind = tunnels.FirstOrDefault(tunnel => !taken.Contains(tunnel.Block.BlockId)
            && tunnel.LeftBehindBy(identity.Label ?? string.Empty)
            && RexForwardTunnel.Matches(forward, tunnel.Info));

        LocalListener? listener = null;
        string? created = null;
        try
        {
            if (forward is RexForward.Local local)
            {
                listener = await ListenAsync(local.Listen, leftBehind?.Info.ClientAddress, cancellationToken);
                if (leftBehind is not null && !RexForwardTunnel.AddressMatches(listener.Address, leftBehind.Info.ClientAddress))
                {
                    leftBehind = null;
                }
            }

            string blockId;
            if (leftBehind is not null)
            {
                blockId = leftBehind.Block.BlockId;
                await api.CallAsync(new SessionOwnBlockRequest(SessionId, [blockId], SessionOwnBlockRequest.Take), cancellationToken);
                taken.Add(blockId);
            }
            else
            {
                var (flavor, options) = RexForwardTunnel.Options(forward, listener?.Address);
                var response = await api.CallAsync(
                    new SessionNewBlockRequest(SessionId, flavor, RexForwardTunnel.Label(forward, listener?.Address), options),
                    cancellationToken);
                blockId = created = response.BlockId
                    ?? throw new RexProtocolException("The Rex server created the tunnel block without an ID.");
            }

            var listen = listener?.Address ?? await ServerListenAsync(blockId, cancellationToken);
            return new RunningForward(new RexStartedForward(forward, blockId, listen, leftBehind is not null), listener, stopping.Token);
        }
        catch (RexApiException ex)
        {
            await UndoAsync(listener, created);
            throw new RexForwardException($"The Rex server at {api.Endpoint} refused forward {forward.Spec}: {ex.Message}", ex);
        }
        catch
        {
            await UndoAsync(listener, created);
            throw;
        }
    }

    private async Task UndoAsync(LocalListener? listener, string? createdBlock)
    {
        listener?.Dispose();
        if (createdBlock is not null)
        {
            using var timeout = new CancellationTokenSource(CloseTimeout);
            await QuietlyAsync(api.CallAsync(new BlockCloseRequest(SessionId, createdBlock), timeout.Token));
        }
    }

    /// <summary>
    /// Listens for a -L forward. A forward on port 0 that takes over a block listens on the block's old port if it's free,
    /// so the address people use keeps working.
    /// </summary>
    private static async Task<LocalListener> ListenAsync(RexSocketAddress listen, string? previous, CancellationToken cancellationToken)
    {
        if (listen is RexSocketAddress.Tcp { Port: 0 } tcp && RexForwardTunnel.TryParseTcp(previous, out var old) && old.Port > 0)
        {
            try
            {
                return await LocalListener.ListenAsync(tcp with { Port = old.Port }, cancellationToken);
            }
            catch (RexForwardException)
            {
                // Taken since; pick another, and create a new block for it.
            }
        }

        return await LocalListener.ListenAsync(listen, cancellationToken);
    }

    /// <summary>Where a listen tunnel listens on the server, with a picked port or the agent's socket.</summary>
    private async Task<RexSocketAddress> ServerListenAsync(string blockId, CancellationToken cancellationToken)
    {
        var info = await api.CallAsync(new TunnelInfoRequest(SessionId, blockId), cancellationToken);
        return RexForwardTunnel.ParseAddress(info.Address ?? info.RequestedPath ?? string.Empty);
    }

    private static async Task QuietlyAsync(Task call)
    {
        try
        {
            await call;
        }
        catch (Exception ex) when (ex is RexApiException or RexProtocolException or OperationCanceledException)
        {
            // The server closes a block once its owner is gone for good, so a failed close leaves it behind only for a while.
        }
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Forwarding {Spec} with block {BlockId}, listening on {Listen} (took over: {TookOver})")]
    private partial void LogStarted(string spec, string blockId, RexSocketAddress listen, bool tookOver);

    [LoggerMessage(Level = LogLevel.Information, Message = "Stopped forwarding {Spec}: {Reason}")]
    private partial void LogStopped(string spec, string reason);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Lost the connection to {Endpoint}; reconnecting")]
    private partial void LogConnectionLost(RexEndpoint endpoint);

    [LoggerMessage(Level = LogLevel.Debug, Message = "Couldn't reconnect to {Endpoint}, trying again in {Delay}: {Error}")]
    private partial void LogReconnectFailed(RexEndpoint endpoint, TimeSpan delay, string error);

    [LoggerMessage(Level = LogLevel.Information, Message = "Reconnected to {Endpoint} (resumed: {Resumed})")]
    private partial void LogReconnected(RexEndpoint endpoint, bool resumed);

    [LoggerMessage(Level = LogLevel.Debug, Message = "A connection through {Spec} failed: {Error}")]
    private partial void LogConnectionFailed(string spec, string error);
}
