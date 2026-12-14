namespace Devlead.Rex.Client.Api.Protocol;

/// <summary>The part of rex server status --json this client reads.</summary>
/// <param name="ApiRevision">The newest API revision the server speaks.</param>
public sealed record ServerStatusResponse(int? ApiRevision);
