namespace Devlead.Rex.Client;

/// <summary>
/// What opening a <see cref="RexLayout"/> created.
/// </summary>
/// <param name="BlockIds">The new blocks, in layout order: before parts first, depth first.</param>
/// <param name="SplitIds">The new splits, the outermost first. Empty when a window holds a single terminal.</param>
public sealed record RexSplitResult(IReadOnlyList<string> BlockIds, IReadOnlyList<string> SplitIds);
