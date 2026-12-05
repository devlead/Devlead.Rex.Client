namespace Devlead.Rex.Client.Api.Protocol;

/// <summary>What <see cref="NewSplitRequest"/> opened, also what rex split --json prints.</summary>
/// <param name="BlockIds">The new blocks, in layout order.</param>
/// <param name="SplitIds">The new splits, the one beside the anchor first.</param>
/// <param name="AnchorId">The block or split that was split.</param>
public sealed record NewSplitResponse(IReadOnlyList<string> BlockIds, IReadOnlyList<string>? SplitIds = null, string? AnchorId = null);
