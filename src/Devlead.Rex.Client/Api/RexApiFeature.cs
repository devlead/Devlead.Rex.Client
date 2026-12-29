namespace Devlead.Rex.Client.Api;

/// <summary>
/// A feature that needs a newer Rex API revision than <see cref="RexApiRevision.Oldest"/>, and the revision it needs.
/// </summary>
/// <param name="Name">What it does, as error messages name it.</param>
/// <param name="Revision">The lowest revision it works with.</param>
/// <remarks>
/// A revision is listed only once this library was checked against a server on it, so a feature may work on a
/// slightly older server than its <paramref name="Revision"/>.
/// </remarks>
public sealed record RexApiFeature(string Name, int Revision)
{
    /// <summary>Sending text, pastes and keys to a terminal in one write, with <see cref="IRexClient.SendInputAsync"/>.</summary>
    public static RexApiFeature TerminalInput { get; } = new("Sending input to a terminal", 41);

    /// <summary>Capturing only part of a terminal, with <see cref="RexCapture.Area"/>.</summary>
    public static RexApiFeature TerminalCaptureArea { get; } = new("Capturing part of a terminal", 41);

    /// <summary>
    /// Sending input to and capturing the terminal of any block that has one, such as a plugin's, through block.method.
    /// Older revisions reach only the terminals of shell blocks.
    /// </summary>
    public static RexApiFeature PluginTerminals { get; } = new("Reaching the terminal of a plugin block", 57);

    /// <summary>Running a block on another of the server's hosts, with <see cref="IRexClient.NewBlockAsync"/>.</summary>
    public static RexApiFeature RemoteBlocks { get; } = new("Running a block on another host", 57);

    /// <summary>Listing the server's block types, with <see cref="IRexClient.GetBlockTypesAsync"/>.</summary>
    public static RexApiFeature BlockTypes { get; } = new("Listing block types", 57);

    /// <summary>Restarting a block plugin, with <see cref="IRexClient.RestartPluginAsync"/>.</summary>
    public static RexApiFeature PluginRestart { get; } = new("Restarting a block plugin", 57);

    /// <summary>Opening files and folders in the block that suits them, with <see cref="IRexClient.OpenItemsAsync"/>.</summary>
    public static RexApiFeature OpenItems { get; } = new("Opening files in a block", 64);

    /// <summary>
    /// Calling any method a block provides, with <see cref="IRexClient.CallBlockMethodAsync"/> and the helpers in
    /// <see cref="RexBlockMethods"/>.
    /// </summary>
    public static RexApiFeature BlockMethods { get; } = new("Calling a block's methods", 57);

    /// <summary>Every feature, oldest first.</summary>
    public static IReadOnlyList<RexApiFeature> All { get; } =
        [TerminalInput, TerminalCaptureArea, PluginTerminals, RemoteBlocks, BlockTypes, PluginRestart, BlockMethods, OpenItems];

    public override string ToString() => $"{Name} (API revision {Revision})";
}
