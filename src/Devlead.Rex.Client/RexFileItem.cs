namespace Devlead.Rex.Client;

/// <summary>A file, folder or link selected in a file browser, as <see cref="RexBlockMethods.GetSelectedItemsAsync"/> reads it.</summary>
/// <param name="Kind">file, directory, link or other. Read a value you don't know as other.</param>
/// <param name="Name">Its file name, such as report.pdf.</param>
/// <param name="Path">Its absolute path on the machine the block runs on. For a link, the link's own path.</param>
/// <param name="MediaType">Its media type, such as application/pdf, or inode/directory for a folder; null when unknown.</param>
/// <param name="Size">A file's size in bytes; null for a folder or when unknown.</param>
/// <param name="ModifiedAt">When it last changed; null when unknown.</param>
public sealed record RexFileItem(
    string Kind,
    string Name,
    string Path,
    string? MediaType,
    long? Size,
    DateTimeOffset? ModifiedAt)
{
    /// <summary>Whether it's a folder.</summary>
    public bool IsDirectory => Kind == "directory";
}
