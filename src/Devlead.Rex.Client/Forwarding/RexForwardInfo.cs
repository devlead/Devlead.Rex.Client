namespace Devlead.Rex.Client.Forwarding;

/// <summary>
/// A forward on the server, as rex forward ls --json lists it.
/// </summary>
/// <param name="SessionId">The session that holds its block.</param>
/// <param name="BlockId">Its block, which rex forward close takes.</param>
/// <param name="State">Whether its owner runs it.</param>
/// <param name="Direction">Which way it goes.</param>
/// <param name="Client">The client that owns it, or owned it last.</param>
/// <param name="ClientLabel">That client's label, the name of its machine; null once the client is gone.</param>
/// <param name="Listen">Where it listens: on the client for <see cref="RexForwardDirection.Local"/>, otherwise on the server.</param>
/// <param name="Connect">Where it connects to: from the server for <see cref="RexForwardDirection.Local"/>, otherwise from the client.</param>
/// <param name="SshAgent">Whether it's the session's SSH agent.</param>
/// <param name="Connections">How many connections it relays now.</param>
public sealed record RexForwardInfo(
    string SessionId,
    string BlockId,
    RexForwardState State,
    RexForwardDirection Direction,
    string? Client,
    string? ClientLabel,
    string Listen,
    string Connect,
    bool SshAgent,
    int Connections);
