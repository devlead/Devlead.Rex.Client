namespace Devlead.Rex.Client.Api.Protocol;

/// <summary>The answer to <see cref="MoveBlockRequest"/>.</summary>
/// <param name="CreatedSplitId">The split created beside the anchor.</param>
/// <param name="RemovedSplitId">The split that held the block before, which the move removed; null for a detached block.</param>
public sealed record MoveBlockResponse(string? CreatedSplitId = null, string? RemovedSplitId = null);
