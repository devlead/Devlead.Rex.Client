using System.Formats.Tar;

namespace Devlead.Rex.Client.Files;

/// <summary>
/// Unpacks a download's tar out of the way, treating it as hostile, then moves it into place by cp's rules.
/// </summary>
internal static class TarExtractor
{
    private const UnixFileMode PermissionBits = (UnixFileMode)0x1FF; // 0777: setuid, setgid and sticky are dropped.

    private static readonly StringComparer NameComparer
        = OperatingSystem.IsWindows() || OperatingSystem.IsMacOS() ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal;

    /// <summary>
    /// Where to unpack a download for <paramref name="destination"/>: a hidden directory beside it, on the same volume, so
    /// the files can be renamed into place.
    /// </summary>
    /// <exception cref="DirectoryNotFoundException">The directory that would hold the destination doesn't exist.</exception>
    public static string StagingDirectory(string destination)
    {
        var path = Path.TrimEndingDirectorySeparator(Path.GetFullPath(destination));
        var directory = Directory.Exists(path) ? path : Path.GetDirectoryName(path);
        if (directory is null || !Directory.Exists(directory))
        {
            throw new DirectoryNotFoundException($"The directory that would hold {destination} doesn't exist.");
        }

        return Path.Combine(directory, string.Create(CultureInfo.InvariantCulture, $".rex-cp-{Guid.NewGuid():N}"));
    }

    /// <summary>
    /// Unpacks the tar in <paramref name="source"/> into <paramref name="staging"/>.
    /// </summary>
    /// <returns>The names of its top-level entries, in order.</returns>
    /// <exception cref="RexCopyException">
    /// The tar names a path outside the staging directory, writes through one of its own links, names an entry twice,
    /// holds a hard link or something that isn't a file, directory or link, holds more than <paramref name="limits"/>,
    /// or has no end marker.
    /// </exception>
    public static async Task<IReadOnlyList<string>> ExtractAsync(
        Stream source, string staging, TarLimits limits, CancellationToken cancellationToken)
    {
        var tracked = new EndTrackingStream(source);
        var directory = Directory.CreateDirectory(staging);
        directory.Attributes |= FileAttributes.Hidden;

        List<string> roots = [];
        HashSet<string> names = [with(NameComparer)];
        HashSet<string> links = [with(NameComparer)];
        List<(string Path, DateTimeOffset Modified, UnixFileMode Mode)> directories = [];
        long size = 0;

        await using var reader = new TarReader(tracked, leaveOpen: true);
        while (await ReadEntryAsync(reader, cancellationToken) is { } entry)
        {
            var name = Validate(entry.Name);
            if (!names.Add(name))
            {
                throw Refuse($"{name} appears twice.");
            }

            if (Parents(name).FirstOrDefault(links.Contains) is { } link)
            {
                throw Refuse($"{name} would be written through the link {link}.");
            }

            var root = name.Split('/')[0];
            if (!roots.Contains(root, NameComparer))
            {
                roots.Add(root);
            }

            if (names.Count > limits.Entries || roots.Count > limits.Roots)
            {
                throw Refuse($"It holds more entries than the {limits.Entries} the server announced.");
            }

            var target = Path.Combine(staging, name.Replace('/', Path.DirectorySeparatorChar));
            Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            var mode = entry.Mode & PermissionBits;

            switch (entry.EntryType)
            {
                case TarEntryType.Directory:
                    Directory.CreateDirectory(target);
                    directories.Add((target, entry.ModificationTime, mode));
                    break;

                case TarEntryType.RegularFile or TarEntryType.V7RegularFile:
                    size += entry.Length;
                    if (size > limits.Size)
                    {
                        throw Refuse($"It holds more than the {limits.Size} bytes the server announced.");
                    }

                    await WriteFileAsync(entry, target, cancellationToken);
                    File.SetLastWriteTimeUtc(target, entry.ModificationTime.UtcDateTime);
                    SetMode(target, mode);
                    break;

                case TarEntryType.SymbolicLink:
                    links.Add(name);
                    File.CreateSymbolicLink(target, entry.LinkName);
                    break;

                case TarEntryType.HardLink:
                    throw Refuse($"{name} is a hard link.");

                default:
                    throw Refuse($"{name} is a {entry.EntryType}, which isn't a file, directory or link.");
            }
        }

        if (tracked.ReachedEnd)
        {
            throw Refuse("It was cut short: it ended without its end marker.");
        }

        // Children change their directory's time, and a read-only directory can't take children, so these go last.
        foreach (var (path, modified, mode) in Enumerable.Reverse(directories))
        {
            Directory.SetLastWriteTimeUtc(path, modified.UtcDateTime);
            SetMode(path, mode);
        }

        return roots;
    }

    /// <summary>
    /// Moves what <see cref="ExtractAsync"/> unpacked to <paramref name="destination"/>. If the destination is a directory,
    /// each top-level entry goes inside it; otherwise the one entry takes its name. A file replaces a file and a directory
    /// is merged into. A file where a directory is, or the reverse, stops the copy before anything changes.
    /// </summary>
    /// <exception cref="IOException">The entries don't fit the destination by those rules.</exception>
    public static void Commit(string staging, IReadOnlyList<string> roots, string destination)
    {
        var path = Path.TrimEndingDirectorySeparator(Path.GetFullPath(destination));
        List<(string From, string To)> moves;

        if (Directory.Exists(path))
        {
            moves = [.. roots.Select(root => (Path.Combine(staging, root), Path.Combine(path, root)))];
        }
        else if (Path.EndsInDirectorySeparator(destination))
        {
            throw new IOException($"{destination} isn't a directory.");
        }
        else if (roots.Count != 1)
        {
            throw new IOException($"{destination} isn't a directory, so it can't take {roots.Count} entries.");
        }
        else
        {
            moves = [(Path.Combine(staging, roots[0]), path)];
        }

        foreach (var (from, to) in moves)
        {
            if (Exists(to) && IsDirectory(from) != IsDirectory(to))
            {
                throw new IOException($"{to} would turn from a {Kind(to)} into a {Kind(from)}. Nothing was changed.");
            }
        }

        foreach (var (from, to) in moves)
        {
            Move(from, to);
        }
    }

    /// <summary>Deletes a staging directory, ignoring what can't be deleted.</summary>
    public static void Clean(string staging)
    {
        try
        {
            if (Directory.Exists(staging))
            {
                Directory.Delete(staging, recursive: true);
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
        }
    }

    private static async Task<TarEntry?> ReadEntryAsync(TarReader reader, CancellationToken cancellationToken)
    {
        try
        {
            return await reader.GetNextEntryAsync(copyData: false, cancellationToken);
        }
        catch (EndOfStreamException ex)
        {
            throw Refuse("It was cut short: it ended without its end marker.", ex);
        }
        catch (Exception ex) when (ex is InvalidDataException or FormatException)
        {
            throw Refuse($"It isn't a valid tar: {ex.Message}", ex);
        }
    }

    private static async Task WriteFileAsync(TarEntry entry, string target, CancellationToken cancellationToken)
    {
        var file = new FileStream(target, FileMode.CreateNew, FileAccess.Write, FileShare.None, 81920, useAsync: true);
        await using (file)
        {
            if (entry.DataStream is { } data)
            {
                await data.CopyToAsync(file, cancellationToken);
            }
        }
    }

    /// <summary>The entry name made relative, with forward slashes, refusing anything that could leave the staging directory.</summary>
    private static string Validate(string name)
    {
        var trimmed = name.TrimEnd('/');
        var unsafeName = trimmed.Length == 0
            || trimmed.StartsWith('/')
            || Path.IsPathRooted(trimmed)
            || (OperatingSystem.IsWindows() && (trimmed.Contains('\\', StringComparison.Ordinal) || trimmed.Contains(':', StringComparison.Ordinal)))
            || trimmed.Split('/').Any(part => part is "" or "." or "..");

        return unsafeName ? throw Refuse($"It names the path \"{name}\", which isn't a plain relative path.") : trimmed;
    }

    private static IEnumerable<string> Parents(string name)
    {
        for (var slash = name.IndexOf('/', StringComparison.Ordinal); slash > 0; slash = name.IndexOf('/', slash + 1))
        {
            yield return name[..slash];
        }
    }

    private static void SetMode(string path, UnixFileMode mode)
    {
        if (!OperatingSystem.IsWindows() && mode != 0)
        {
            File.SetUnixFileMode(path, mode);
        }
    }

    private static void Move(string from, string to)
    {
        if (IsDirectory(from) && Directory.Exists(to))
        {
            foreach (var child in Directory.EnumerateFileSystemEntries(from))
            {
                Move(child, Path.Combine(to, Path.GetFileName(child)));
            }
        }
        else if (IsDirectory(from))
        {
            Directory.Move(from, to);
        }
        else if (Exists(to) && IsDirectory(to))
        {
            throw new IOException($"{to} is a directory, so the file can't replace it. Entries before it were copied.");
        }
        else
        {
            File.Move(from, to, overwrite: true);
        }
    }

    private static bool Exists(string path) => Path.Exists(path) || new FileInfo(path).LinkTarget is not null;

    /// <summary>A directory, and not a link to one.</summary>
    private static bool IsDirectory(string path) => Directory.Exists(path) && new DirectoryInfo(path).LinkTarget is null;

    private static string Kind(string path) => IsDirectory(path) ? "directory" : "file";

    private static RexCopyException Refuse(string reason, Exception? innerException = null)
        => new($"Refused the download from the Rex server: {reason} Nothing was changed.", innerException: innerException);
}
