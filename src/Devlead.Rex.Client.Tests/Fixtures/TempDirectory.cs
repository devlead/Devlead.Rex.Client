using System.Text.RegularExpressions;

namespace Devlead.Rex.Client.Tests;

/// <summary>
/// A directory of its own for one test, deleted afterwards, with helpers to fill it and describe it for snapshots.
/// </summary>
public sealed partial class TempDirectory : IDisposable
{
    /// <summary>The time files are given, so snapshots stay the same.</summary>
    public static readonly DateTime ModifiedAt = new(2026, 3, 4, 5, 6, 7, DateTimeKind.Utc);

    public TempDirectory()
    {
        Path = Directory.CreateDirectory(
            System.IO.Path.Combine(System.IO.Path.GetTempPath(), "rexclient-tests", Guid.NewGuid().ToString("N"))).FullName;
    }

    public string Path { get; }

    /// <summary>The full path of <paramref name="relative"/>, given with forward slashes.</summary>
    public string this[string relative] => System.IO.Path.Combine(Path, relative.Replace('/', System.IO.Path.DirectorySeparatorChar));

    /// <summary>Writes a file 0644, at <see cref="ModifiedAt"/>, creating its directories 0755.</summary>
    public string AddFile(string relative, string content)
    {
        var path = this[relative];
        AddDirectory(System.IO.Path.GetDirectoryName(relative.Replace('/', System.IO.Path.DirectorySeparatorChar)) ?? string.Empty);
        File.WriteAllText(path, content);
        File.SetLastWriteTimeUtc(path, ModifiedAt);
        if (!OperatingSystem.IsWindows())
        {
            File.SetUnixFileMode(path, (UnixFileMode)0x1A4);
        }

        ResetParents(path);
        return path;
    }

    /// <summary>Creates a directory 0755, at <see cref="ModifiedAt"/>.</summary>
    public string AddDirectory(string relative)
    {
        var path = this[relative];
        Directory.CreateDirectory(path);
        Directory.SetLastWriteTimeUtc(path, ModifiedAt);
        if (!OperatingSystem.IsWindows())
        {
            File.SetUnixFileMode(path, (UnixFileMode)0x1ED);
        }

        ResetParents(path);
        return path;
    }

    /// <summary>
    /// Sets the directories above <paramref name="path"/>, up to this one, back to <see cref="ModifiedAt"/>. Unix moves
    /// a directory's time when an entry is created in it.
    /// </summary>
    private void ResetParents(string path)
    {
        for (var parent = System.IO.Path.GetDirectoryName(path);
             parent is not null && parent.Length > Path.Length;
             parent = System.IO.Path.GetDirectoryName(parent))
        {
            Directory.SetLastWriteTimeUtc(parent, ModifiedAt);
        }
    }

    /// <summary>Everything under it, by relative path: what each is, and a file's content and time.</summary>
    public IReadOnlyList<string> Describe()
        => [.. new DirectoryInfo(Path)
            .EnumerateFileSystemInfos("*", SearchOption.AllDirectories)
            .Select(info => (Name: System.IO.Path.GetRelativePath(Path, info.FullName).Replace('\\', '/'), Info: info))
            .OrderBy(item => item.Name, StringComparer.Ordinal)
            .Select(item => item.Info switch
            {
                { LinkTarget: { } target } => $"{item.Name} -> {target}",
                DirectoryInfo => $"{item.Name}/",
                _ => $"{item.Name}: \"{File.ReadAllText(item.Info.FullName)}\" {item.Info.LastWriteTimeUtc:O}",
            })];

    /// <summary>Replaces its path in <paramref name="text"/>, and makes the rest of a path use forward slashes.</summary>
    public string Scrub(string text)
        => ScrubRefs(text.Replace(Path, "{temp}", StringComparison.OrdinalIgnoreCase)).Replace('\\', '/');

    public void Dispose()
    {
        try
        {
            Directory.Delete(Path, recursive: true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
        }
    }

    /// <summary>The ref of an upload or download is a new UUID each time.</summary>
    private static string ScrubRefs(string text) => RefPattern().Replace(text, "$1:{ref}");

    [GeneratedRegex("(upload|download):[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}")]
    private static partial Regex RefPattern();
}
