namespace Devlead.Rex.Client.Api.Protocol;

/// <summary>The answer to <see cref="FsDownloadBeginRequest"/>: the ticket, and what the tar will hold.</summary>
public sealed record FsDownloadBeginResponse(string Ticket, long ExpiresInMs, long Roots, long Entries, long Size);
