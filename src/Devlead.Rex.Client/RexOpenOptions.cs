namespace Devlead.Rex.Client;

/// <summary>How <see cref="IRexClient.OpenItemsAsync"/> opens files and folders.</summary>
/// <param name="Index">The item to show first, counting from 0. Its type picks the block.</param>
/// <param name="With">
/// The flavor to open them with, such as <see cref="RexFlavors.FileViewer"/>, even if it doesn't claim their type. Null
/// lets the server choose, as the open.handlers setting in init.lua tells it.
/// </param>
/// <param name="Side">
/// <see cref="RexSplit.Right"/> or <see cref="RexSplit.Below"/> the opener. Null divides the opener's longer side.
/// </param>
public sealed record RexOpenOptions(int Index = 0, string? With = null, RexSplit? Side = null);
