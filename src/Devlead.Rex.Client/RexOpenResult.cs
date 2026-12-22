namespace Devlead.Rex.Client;

/// <summary>The block <see cref="IRexClient.OpenItemsAsync"/> opened.</summary>
/// <param name="BlockId">The new block.</param>
/// <param name="Flavor">Its flavor, such as <see cref="RexFlavors.FileViewer"/>.</param>
/// <param name="MediaType">The type the server found for the first item, such as text/csv, or inode/directory.</param>
public sealed record RexOpenResult(string BlockId, string Flavor, string MediaType);
