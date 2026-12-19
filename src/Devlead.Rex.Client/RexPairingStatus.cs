namespace Devlead.Rex.Client;

/// <summary>The state of pairing devices with the Rex server, in <see cref="RexServerStatus.Pairing"/>.</summary>
/// <param name="State">off, starting or on. Treat a value you don't know as starting.</param>
/// <param name="Error">Why pairing couldn't come online, such as no network.</param>
/// <param name="OpenUntil">Until when a new device can ask to pair; null when none can.</param>
public sealed record RexPairingStatus(string State, string? Error, DateTimeOffset? OpenUntil);
