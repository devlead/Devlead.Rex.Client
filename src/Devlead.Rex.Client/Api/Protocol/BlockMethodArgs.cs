namespace Devlead.Rex.Client.Api.Protocol;

/// <summary>The arguments and results of the block methods <see cref="RexBlockMethods"/> wraps.</summary>
public static class BlockMethodArgs
{
    /// <summary>com.superlogical.fs go_to: the folder to show.</summary>
    public sealed record GoToFolder(string Path)
    {
        public const string Method = "go_to";
    }

    /// <summary>com.superlogical.fs rename: the new name, and the item; null renames the selected one.</summary>
    public sealed record Rename(string Name, string? Path = null)
    {
        public const string Method = "rename";
    }

    /// <summary>com.superlogical.fs selected takes no arguments.</summary>
    public const string Selected = "selected";

    /// <summary>The answer to com.superlogical.fs selected.</summary>
    public sealed record SelectedResponse(IReadOnlyList<SelectedItem>? Items);

    /// <param name="Kind">file, directory, link or other.</param>
    /// <param name="Name">Its file name.</param>
    /// <param name="Path">Its absolute path where the block runs.</param>
    /// <param name="Mime">Its media type; null when unknown.</param>
    /// <param name="Size">A file's size in bytes; null for a folder or when unknown.</param>
    /// <param name="ModifiedAt">When it last changed; null when unknown.</param>
    public sealed record SelectedItem(
        string? Kind,
        string? Name,
        string? Path,
        string? Mime = null,
        long? Size = null,
        DateTimeOffset? ModifiedAt = null);

    /// <summary>com.superlogical.viewer show_view: the view to show.</summary>
    public sealed record ShowView(string View)
    {
        public const string Method = "show_view";
    }
}
