namespace Devlead.Rex.Client.Forwarding;

/// <summary>
/// Forwards TCP ports and Unix sockets through a Rex server, as rex forward does: in-process, through the server's
/// control API, with a tunnel block per forward.
/// </summary>
public interface IRexPortForwarder
{
    /// <summary>
    /// Starts <paramref name="forwards"/>, taking over blocks this machine left behind for the same forwards, and keeps
    /// them running, reconnecting when the connection drops, until the result is disposed.
    /// </summary>
    /// <exception cref="RexForwardException">The server can't be reached, or refused a forward. None are left running.</exception>
    /// <exception cref="ArgumentException">No session has the ID or label in <paramref name="options"/>.</exception>
    Task<RexForwardRun> StartAsync(
        IReadOnlyList<RexForward> forwards, RexForwardOptions? options = null, CancellationToken cancellationToken = default);

    /// <summary>The forwards in the session, or in every session with <paramref name="allSessions"/>.</summary>
    Task<IReadOnlyList<RexForwardInfo>> ListAsync(
        RexForwardOptions? options = null, bool allSessions = false, CancellationToken cancellationToken = default);

    /// <summary>
    /// Closes forwards by block ID, or by an end of it that only one forward's ID has, and returns the IDs it closed.
    /// The forwarders running them stop those forwards.
    /// </summary>
    /// <exception cref="ArgumentException">An ID matches no forward, or more than one.</exception>
    Task<IReadOnlyList<string>> CloseAsync(
        IReadOnlyList<string> ids, RexForwardOptions? options = null, CancellationToken cancellationToken = default);

    /// <summary>Closes the forwards whose owner is gone, and returns the IDs it closed.</summary>
    Task<IReadOnlyList<string>> CloseOrphanedAsync(RexForwardOptions? options = null, CancellationToken cancellationToken = default);

    /// <summary>Closes every forward in the session, and returns the IDs it closed.</summary>
    Task<IReadOnlyList<string>> CloseAllAsync(RexForwardOptions? options = null, CancellationToken cancellationToken = default);
}
