namespace Devlead.Rex.Client.Testing;

/// <summary>
/// A file, directory or link in a <see cref="FakeRexFileSystem"/>.
/// </summary>
/// <param name="Path">Its absolute path, with forward slashes, such as /home/rex/notes.txt.</param>
/// <param name="Kind">What it is.</param>
/// <param name="Content">A file's bytes, as UTF-8 text so snapshots can show them. Null for a directory or link.</param>
/// <param name="LinkTarget">What a link points at. Null otherwise.</param>
/// <param name="Mode">Its permission bits.</param>
/// <param name="ModifiedAt">When it last changed.</param>
public sealed record FakeRexFile(
    string Path,
    FakeRexFileKind Kind,
    string? Content,
    string? LinkTarget,
    UnixFileMode Mode,
    DateTimeOffset ModifiedAt);
