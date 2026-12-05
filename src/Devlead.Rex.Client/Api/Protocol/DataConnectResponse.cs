namespace Devlead.Rex.Client.Api.Protocol;

/// <summary>The answer to <see cref="DataConnectRequest"/>.</summary>
/// <param name="Ticket">The single-use ticket to send in the data connection's HELLO.</param>
/// <param name="ExpiresInMs">How long the ticket stays valid.</param>
public sealed record DataConnectResponse(string Ticket, long ExpiresInMs);
