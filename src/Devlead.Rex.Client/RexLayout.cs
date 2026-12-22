using Devlead.Rex.Client.Api.Protocol;

namespace Devlead.Rex.Client;

/// <summary>
/// A layout to open in one call: a terminal, a block of any flavor, or a split of two layouts with a ratio, nested as
/// deep as needed.
/// </summary>
public abstract record RexLayout
{
    private RexLayout()
    {
    }

    /// <summary>A terminal block running <paramref name="Command"/>.</summary>
    /// <param name="Label">The title Rex shows.</param>
    /// <param name="Command">The program and its arguments. Without <see cref="RexTerminalOptions.Shell"/> it runs directly.</param>
    /// <param name="WorkingDirectory">The working directory, or null for the server's default.</param>
    /// <param name="Options">Environment, keep-open and shell options, or null for none.</param>
    public sealed record Terminal(
        string Label,
        IReadOnlyList<string> Command,
        string? WorkingDirectory = null,
        RexTerminalOptions? Options = null) : RexLayout;

    /// <summary>
    /// A block of any flavor that <see cref="IRexClient.GetBlockTypesAsync"/> lists, such as
    /// <see cref="RexFlavors.FileBrowser"/> or a block plugin's. For a terminal, <see cref="Terminal"/> is simpler.
    /// </summary>
    /// <param name="Flavor">The full flavor name, such as com.superlogical.fs.browser.</param>
    /// <param name="Label">The title Rex shows.</param>
    /// <param name="Options">
    /// The flavor's settings, in the shape of its options schema, or null for its defaults. Rex passes them to the
    /// block's creator unchanged.
    /// </param>
    public sealed record Block(string Flavor, string Label, JsonElement? Options = null) : RexLayout
    {
        /// <summary>The full flavor name.</summary>
        public string Flavor { get; init; } = !string.IsNullOrWhiteSpace(Flavor)
            ? Flavor
            : throw new ArgumentException("A block needs a flavor.", nameof(Flavor));

        /// <summary>A <see cref="RexFlavors.FileBrowser"/> block. Rex 1.1.0-preview.1 and later.</summary>
        /// <param name="label">The title Rex shows.</param>
        /// <param name="workingDirectory">
        /// The folder it opens: an absolute path, or one starting with ~ for the home directory. It must exist. Null
        /// opens the home directory.
        /// </param>
        public static Block FileBrowser(string label = "Files", string? workingDirectory = null)
            => new(
                RexFlavors.FileBrowser,
                label,
                workingDirectory is null
                    ? null
                    : JsonSerializer.SerializeToElement(new FsBlockOptions(workingDirectory), RexJsonContext.Default.FsBlockOptions));

        /// <summary>A <see cref="RexFlavors.FileViewer"/> block. Rex 1.1.0-preview.2 and later.</summary>
        /// <param name="path">
        /// The file or folder it shows: an absolute path, or one starting with ~ for the home directory. Null leaves it
        /// empty until a file is dropped on it.
        /// </param>
        /// <param name="label">The title Rex shows.</param>
        public static Block FileViewer(string? path, string label = "File")
            => new(
                RexFlavors.FileViewer,
                label,
                path is null
                    ? null
                    : JsonSerializer.SerializeToElement(new FileViewerOptions(path), RexJsonContext.Default.FileViewerOptions));
    }

    /// <summary>Two layouts beside each other.</summary>
    /// <param name="Direction">Side by side or one above the other.</param>
    /// <param name="Ratio">The before (left or top) part's share, between 0 and 1.</param>
    /// <param name="Before">The left or top part.</param>
    /// <param name="After">The right or bottom part.</param>
    public sealed record Split(RexDirection Direction, double Ratio, RexLayout Before, RexLayout After) : RexLayout
    {
        /// <summary>The before (left or top) part's share, between 0 and 1.</summary>
        public double Ratio { get; init; } = Ratio is > 0 and < 1
            ? Ratio
            : throw new ArgumentOutOfRangeException(nameof(Ratio), Ratio, "A split's ratio is between 0 and 1.");
    }
}
