namespace Devlead.Rex.Client;

/// <summary>
/// The window <see cref="IRexClient.NewWindowAsync"/> opened.
/// </summary>
/// <param name="WindowId">The window.</param>
/// <param name="BlockIds">Its blocks, in layout order.</param>
public sealed record RexWindowResult(string WindowId, IReadOnlyList<string> BlockIds);
