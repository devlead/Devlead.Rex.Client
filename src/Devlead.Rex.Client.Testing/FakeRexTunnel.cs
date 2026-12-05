namespace Devlead.Rex.Client.Testing;

/// <summary>
/// A tunnel block a <see cref="FakeRexServer"/> holds, as rex forward ls shows it.
/// </summary>
/// <param name="BlockId">The block's ID.</param>
/// <param name="SessionId">The session it's in.</param>
/// <param name="Label">Its label, such as fwd -L 127.0.0.1:8080:localhost:80.</param>
/// <param name="Flavor">dial or listen.</param>
/// <param name="Target">For a dial tunnel, what it connects to.</param>
/// <param name="Address">For a listen tunnel, where it listens, as its info reports it.</param>
/// <param name="Owner">The client that owns it.</param>
/// <param name="Options">The options it was created with, as JSON.</param>
public sealed record FakeRexTunnel(
    string BlockId,
    string SessionId,
    string Label,
    string Flavor,
    string? Target,
    string? Address,
    string? Owner,
    string Options);
