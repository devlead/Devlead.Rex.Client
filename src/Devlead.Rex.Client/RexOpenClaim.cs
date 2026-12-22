namespace Devlead.Rex.Client;

/// <summary>Types of file a <see cref="RexBlockType"/> opens, for <see cref="IRexClient.OpenItemsAsync"/>.</summary>
/// <param name="Types">Media types, such as text/csv, image/* for all images, or */* for everything.</param>
/// <param name="Fallback">
/// Whether it is used only when no block claims the type at the default rank. The more specific type still wins.
/// </param>
/// <param name="Many">Whether the block takes several items at once.</param>
public sealed record RexOpenClaim(IReadOnlyList<string> Types, bool Fallback, bool Many);
