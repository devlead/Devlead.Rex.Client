namespace Devlead.Rex.Client.Forwarding;

/// <summary>
/// A forward that runs, with the address it actually listens on.
/// </summary>
/// <param name="Forward">The forward as it was asked for.</param>
/// <param name="BlockId">Its tunnel block on the server.</param>
/// <param name="Listen">
/// Where it listens, with a picked port filled in: on this machine for <see cref="RexForward.Local"/>, and on the server
/// for <see cref="RexForward.Remote"/> and <see cref="RexForward.SshAgent"/>, whose socket the server picks.
/// </param>
/// <param name="TookOver">Whether it took over a block this machine left behind, rather than creating one.</param>
public sealed record RexStartedForward(RexForward Forward, string BlockId, RexSocketAddress Listen, bool TookOver);
