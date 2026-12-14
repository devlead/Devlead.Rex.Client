using Devlead.Rex.Client.Api;
using Devlead.Rex.Client.Api.Protocol;

namespace Devlead.Rex.Client.Forwarding;

/// <summary>
/// Forwards in-process, as rex forward does: a tunnel block per forward on the server, and a data stream per connection.
/// </summary>
/// <remarks>
/// The client says it's this machine, by its name as the hello's label, as the rex CLI does: that's how a later run on
/// the same machine knows which blocks it left behind.
/// </remarks>
public sealed class RexApiPortForwarder(
    RexHostResolver hosts,
    IRexStreamConnector connector,
    RexEnvironment environment,
    TimeProvider time,
    ILogger<RexApiPortForwarder> logger,
    RexClientOptions? options = null) : IRexPortForwarder
{
    /// <summary>The label of a session created for forwards on a server that has none.</summary>
    public const string SessionLabel = "rex forward";

    public async Task<RexForwardRun> StartAsync(
        IReadOnlyList<RexForward> forwards, RexForwardOptions? options = null, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(forwards);
        if (forwards.Count == 0)
        {
            throw new ArgumentException("There's nothing to forward.", nameof(forwards));
        }

        options ??= new RexForwardOptions();
        var identity = Identity();
        var api = await ConnectAsync(options.Host, identity, cancellationToken);

        string sessionId;
        try
        {
            (sessionId, _) = await RexSessionPicker.PickAsync(api, options.Session, ContextBlock(options), SessionLabel, cancellationToken);
        }
        catch
        {
            await api.DisposeAsync();
            throw;
        }

        return await RexForwardRun.StartAsync(api, sessionId, forwards, connector, identity, time, logger, cancellationToken);
    }

    public async Task<IReadOnlyList<RexForwardInfo>> ListAsync(
        RexForwardOptions? options = null, bool allSessions = false, CancellationToken cancellationToken = default)
    {
        options ??= new RexForwardOptions();
        await using var api = await ConnectAsync(options.Host, Identity(), cancellationToken);
        var result = new List<RexForwardInfo>();

        foreach (var sessionId in await SessionsAsync(api, options, allSessions, cancellationToken))
        {
            await api.CallAsync(new SessionAttachRequest(sessionId), cancellationToken);
            result.AddRange((await TunnelBlock.ListAsync(api, sessionId, cancellationToken)).Select(tunnel => tunnel.ToInfo()));
        }

        return result;
    }

    public Task<IReadOnlyList<string>> CloseAsync(
        IReadOnlyList<string> ids, RexForwardOptions? options = null, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(ids);
        return CloseWhereAsync(options, tunnels => [.. ids.Select(id => Find(tunnels, id)).DistinctBy(tunnel => tunnel.Block.BlockId)], cancellationToken);
    }

    public Task<IReadOnlyList<string>> CloseOrphanedAsync(RexForwardOptions? options = null, CancellationToken cancellationToken = default)
        => CloseWhereAsync(options, tunnels => [.. tunnels.Where(tunnel => tunnel.State == RexForwardState.Orphaned)], cancellationToken);

    public Task<IReadOnlyList<string>> CloseAllAsync(RexForwardOptions? options = null, CancellationToken cancellationToken = default)
        => CloseWhereAsync(options, tunnels => tunnels, cancellationToken);

    private async Task<IReadOnlyList<string>> CloseWhereAsync(
        RexForwardOptions? options,
        Func<IReadOnlyList<TunnelBlock>, IReadOnlyList<TunnelBlock>> select,
        CancellationToken cancellationToken)
    {
        options ??= new RexForwardOptions();
        await using var api = await ConnectAsync(options.Host, Identity(), cancellationToken);
        var tunnels = new List<TunnelBlock>();
        foreach (var sessionId in await SessionsAsync(api, options, allSessions: false, cancellationToken))
        {
            await api.CallAsync(new SessionAttachRequest(sessionId), cancellationToken);
            tunnels.AddRange(await TunnelBlock.ListAsync(api, sessionId, cancellationToken));
        }

        var closed = new List<string>();
        foreach (var tunnel in select(tunnels))
        {
            await api.CallAsync(new BlockCloseRequest(tunnel.SessionId, tunnel.Block.BlockId), cancellationToken);
            closed.Add(tunnel.Block.BlockId);
        }

        return closed;
    }

    /// <summary>The forward with ID <paramref name="id"/>, or the only one whose ID ends with it.</summary>
    private static TunnelBlock Find(IReadOnlyList<TunnelBlock> tunnels, string id)
    {
        if (tunnels.FirstOrDefault(tunnel => tunnel.Block.BlockId == id) is { } exact)
        {
            return exact;
        }

        return tunnels.Where(tunnel => tunnel.Block.BlockId.EndsWith(id, StringComparison.OrdinalIgnoreCase)).ToList() switch
        {
            [var only] when id.Length > 0 => only,
            [] or [_] => throw new ArgumentException($"No forward has the ID \"{id}\".", nameof(id)),
            var several => throw new ArgumentException(
                $"\"{id}\" matches {several.Count} forwards: {string.Join(", ", several.Select(tunnel => tunnel.Block.BlockId))}", nameof(id)),
        };
    }

    /// <summary>The sessions to look in: every one, the one asked for, or the default as starting forwards picks it.</summary>
    private async Task<IReadOnlyList<string>> SessionsAsync(
        RexApiClient api, RexForwardOptions options, bool allSessions, CancellationToken cancellationToken)
    {
        var sessions = (await api.CallAsync(new SessionListRequest(), cancellationToken)).Sessions ?? [];
        if (allSessions)
        {
            return [.. sessions.Select(session => session.SessionId)];
        }

        // Without sessions there are no forwards, and looking mustn't create a session.
        if (sessions.Count == 0 && options.Session is null)
        {
            return [];
        }

        var (sessionId, _) = await RexSessionPicker.PickAsync(api, options.Session, ContextBlock(options), SessionLabel, cancellationToken);
        return [sessionId];
    }

    /// <summary>This process's pane, when forwarding through the server it runs under, as REX_BLOCK picks the session.</summary>
    private string? ContextBlock(RexForwardOptions options) => string.IsNullOrEmpty(options.Host) ? environment.Block : null;

    private RexConnectOptions Identity() => RexClientIdentity.Connect(options, Environment.MachineName);

    private async Task<RexApiClient> ConnectAsync(string? host, RexConnectOptions identity, CancellationToken cancellationToken)
    {
        try
        {
            var endpoint = await hosts.ResolveAsync(host, cancellationToken);
            return await RexApiClient.ConnectAsync(connector, endpoint, identity, cancellationToken);
        }
        catch (RexProtocolException ex)
        {
            throw new RexForwardException($"Can't reach the Rex server to forward through: {ex.Message}", ex);
        }
    }
}
