namespace Devlead.Rex.Client;

/// <summary>Where the Rex server listens, in <see cref="RexServerStatus"/>.</summary>
/// <param name="Endpoint">The endpoint, as REX_SERVER and --server name it.</param>
/// <param name="Transport">Such as unix, named_pipe or tcp.</param>
/// <param name="Primary">Whether it's the server's main listener.</param>
public sealed record RexServerListener(string Endpoint, string? Transport, bool Primary);
