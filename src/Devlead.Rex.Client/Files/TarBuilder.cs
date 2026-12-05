using System.Formats.Tar;

namespace Devlead.Rex.Client.Files;

/// <summary>
/// Builds the tar an upload sends: plain PAX, relative names with forward slashes, each directory before what it holds,
/// with permission bits and modification times.
/// </summary>
internal static class TarBuilder
{
    /// <summary>
    /// Walks <paramref name="sources"/> by cp's rules: a link named as a source is followed, links inside a directory stay
    /// links, and a directory needs <paramref name="recursive"/>.
    /// </summary>
    /// <exception cref="ArgumentException">There's nothing to copy.</exception>
    /// <exception cref="FileNotFoundException">A source doesn't exist.</exception>
    /// <exception cref="IOException">A source is a directory without recursive, or two sources have the same name.</exception>
    public static TarPlan Plan(IReadOnlyList<string> sources, bool recursive)
    {
        if (sources.Count == 0)
        {
            throw new ArgumentException("There's nothing to copy.", nameof(sources));
        }

        List<TarItem> items = [];
        HashSet<string> rootNames = [with(StringComparer.Ordinal)];
        long size = 0;

        foreach (var source in sources)
        {
            var path = Path.TrimEndingDirectorySeparator(Path.GetFullPath(source));
            var name = Path.GetFileName(path);
            if (name.Length == 0)
            {
                throw new IOException($"{source} has no name to copy it under.");
            }

            if (!rootNames.Add(name))
            {
                throw new IOException($"Two sources are named {name}, and they would land in the same place.");
            }

            FileSystemInfo info = Directory.Exists(path) ? new DirectoryInfo(path)
                : File.Exists(path) ? new FileInfo(path)
                : throw new FileNotFoundException($"{source} doesn't exist.", source);

            if (info.LinkTarget is not null)
            {
                info = info.ResolveLinkTarget(returnFinalTarget: true) is { Exists: true } target
                    ? target
                    : throw new FileNotFoundException($"{source} is a link to something that doesn't exist.", source);
            }

            if (info is DirectoryInfo && !recursive)
            {
                throw new IOException($"{source} is a directory. Copy it recursively to send everything in it.");
            }

            Add(info, name);
        }

        return new TarPlan(items, rootNames.Count, items.Count, size);

        void Add(FileSystemInfo info, string entryName)
        {
            items.Add(new TarItem(info, entryName));

            switch (info)
            {
                // A link inside a directory goes as a link, whatever it points at.
                case { LinkTarget: not null }:
                    break;

                case DirectoryInfo directory:
                    foreach (var child in directory.EnumerateFileSystemInfos().OrderBy(child => child.Name, StringComparer.Ordinal))
                    {
                        Add(child, $"{entryName}/{child.Name}");
                    }

                    break;

                case FileInfo file:
                    size += file.Length;
                    break;
            }
        }
    }

    /// <summary>Writes the tar of <paramref name="plan"/> to <paramref name="destination"/>, ending with its end marker.</summary>
    public static async Task WriteAsync(TarPlan plan, Stream destination, CancellationToken cancellationToken)
    {
        await using var writer = new TarWriter(destination, TarEntryFormat.Pax, leaveOpen: true);
        foreach (var (source, name) in plan.Items)
        {
            var entry = source switch
            {
                { LinkTarget: { } target } => new PaxTarEntry(TarEntryType.SymbolicLink, name) { LinkName = target.Replace(Path.DirectorySeparatorChar, '/') },
                DirectoryInfo => new PaxTarEntry(TarEntryType.Directory, name + "/"),
                _ => new PaxTarEntry(TarEntryType.RegularFile, name),
            };
            entry.ModificationTime = source.LastWriteTimeUtc;
            entry.Mode = ModeOf(source);

            if (entry.EntryType == TarEntryType.RegularFile)
            {
                var data = new FileStream(source.FullName, FileMode.Open, FileAccess.Read, FileShare.Read, 81920, useAsync: true);
                await using (data)
                {
                    entry.DataStream = data;
                    await writer.WriteEntryAsync(entry, cancellationToken);
                }
            }
            else
            {
                await writer.WriteEntryAsync(entry, cancellationToken);
            }
        }

        // Disposing writes the end marker, two blocks of zeros.
    }

    /// <summary>
    /// The permission bits to send. Windows has none, so it sends what a umask of 022 gives: 0644 for a file, 0444 for a
    /// read-only one, and 0755 for a directory or link. rex cp sends 0666 and 0777, but files on Windows aren't programs
    /// or shared with other users, so they shouldn't land executable or writable by everyone.
    /// </summary>
    private static UnixFileMode ModeOf(FileSystemInfo source)
    {
        if (!OperatingSystem.IsWindows())
        {
            return source.UnixFileMode;
        }

        const UnixFileMode ReadAll = UnixFileMode.UserRead | UnixFileMode.GroupRead | UnixFileMode.OtherRead;
        const UnixFileMode ExecuteAll = UnixFileMode.UserExecute | UnixFileMode.GroupExecute | UnixFileMode.OtherExecute;

        return source switch
        {
            DirectoryInfo or { LinkTarget: not null } => ReadAll | ExecuteAll | UnixFileMode.UserWrite,
            { Attributes: var attributes } when attributes.HasFlag(FileAttributes.ReadOnly) => ReadAll,
            _ => ReadAll | UnixFileMode.UserWrite,
        };
    }
}
