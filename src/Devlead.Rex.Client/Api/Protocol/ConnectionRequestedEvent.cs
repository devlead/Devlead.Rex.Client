namespace Devlead.Rex.Client.Api.Protocol;

/// <summary>
/// The block event a listen tunnel sends for each connection it accepts. Only the client it names opens the stream.
/// </summary>
/// <param name="Ref">The data ref to open with data.connect, within 30 seconds.</param>
/// <param name="Peer">Where the connection came from; empty for a Unix socket.</param>
/// <param name="Client">The client asked to open it: the block's owner when the connection arrived.</param>
public sealed record ConnectionRequestedEvent(string Ref, string Peer, string Client)
{
    public const string Name = "connection_requested";
}
