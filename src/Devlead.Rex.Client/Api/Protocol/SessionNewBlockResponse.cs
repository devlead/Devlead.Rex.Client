namespace Devlead.Rex.Client.Api.Protocol;

/// <summary>The answer to <see cref="SessionNewBlockRequest"/>.</summary>
public sealed record SessionNewBlockResponse(string? BlockId);
