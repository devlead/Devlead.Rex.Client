namespace Devlead.Rex.Client.Api.Protocol;

/// <summary>The answer to <see cref="FsUploadBeginRequest"/>.</summary>
/// <param name="Ticket">The single-use ticket for the data stream.</param>
/// <param name="ExpiresInMs">How long the ticket stays valid.</param>
/// <param name="Path">The destination as an absolute path on the machine of the server.</param>
public sealed record FsUploadBeginResponse(string Ticket, long ExpiresInMs, string Path);
