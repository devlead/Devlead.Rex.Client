using System.Formats.Tar;
using System.Text.RegularExpressions;

namespace Devlead.Rex.Client.Testing;

/// <summary>
/// The files a <see cref="FakeRexServer"/>'s fs blocks copy to and from: absolute paths with forward slashes, under a home
/// of <see cref="Home"/>. It takes and gives tars by the rules of the real fs block.
/// </summary>
public sealed class FakeRexFileSystem
{
    /// <summary>The home directory, which ~ and relative paths start from.</summary>
    public const string Home = "/home/rex";

    /// <summary>The modification time of what's added without one.</summary>
    public static readonly DateTimeOffset DefaultModifiedAt = new(2026, 1, 2, 3, 4, 5, TimeSpan.Zero);

    private const UnixFileMode FileMode = (UnixFileMode)0x1A4; // 0644
    private const UnixFileMode DirectoryMode = (UnixFileMode)0x1ED; // 0755
    private const UnixFileMode LinkMode = (UnixFileMode)0x1FF; // 0777
    private const int EndMarkerLength = 1024;

    private readonly Lock gate = new();
    private readonly SortedDictionary<string, FakeRexFile> files = [with(StringComparer.Ordinal)];

    public FakeRexFileSystem()
    {
        AddDirectory("/");
        AddDirectory(Home);
    }

    /// <summary>Everything in it, by path.</summary>
    public IReadOnlyList<FakeRexFile> Files
    {
        get
        {
            lock (gate)
            {
                return [.. files.Values];
            }
        }
    }

    /// <summary>Adds a file, and the directories that hold it.</summary>
    public FakeRexFile AddFile(string path, string content, UnixFileMode mode = FileMode, DateTimeOffset? modifiedAt = null)
        => Add(new(Resolve(path), FakeRexFileKind.File, content, null, mode, modifiedAt ?? DefaultModifiedAt));

    /// <summary>Adds a directory, and the directories that hold it.</summary>
    public FakeRexFile AddDirectory(string path, UnixFileMode mode = DirectoryMode, DateTimeOffset? modifiedAt = null)
        => Add(new(Resolve(path), FakeRexFileKind.Directory, null, null, mode, modifiedAt ?? DefaultModifiedAt));

    /// <summary>Adds a link, and the directories that hold it.</summary>
    public FakeRexFile AddLink(string path, string target, DateTimeOffset? modifiedAt = null)
        => Add(new(Resolve(path), FakeRexFileKind.Link, null, target, LinkMode, modifiedAt ?? DefaultModifiedAt));

    /// <summary>What's at <paramref name="path"/>, if anything.</summary>
    public FakeRexFile? Get(string path)
    {
        lock (gate)
        {
            return files.GetValueOrDefault(Resolve(path));
        }
    }

    /// <summary>
    /// Makes <paramref name="path"/> absolute as the fs block does: ~ is <see cref="Home"/>, and a relative path starts from
    /// <paramref name="workingDirectory"/>.
    /// </summary>
    public static string Resolve(string path, string workingDirectory = Home)
    {
        var expanded = path switch
        {
            "" => workingDirectory,
            "~" => Home,
            _ when path.StartsWith("~/", StringComparison.Ordinal) => Home + path[1..],
            _ when path.StartsWith('/') => path,
            _ => $"{Resolve(workingDirectory)}/{path}",
        };

        List<string> parts = [];
        foreach (var part in expanded.Split('/', StringSplitOptions.RemoveEmptyEntries))
        {
            switch (part)
            {
                case ".":
                    break;
                case "..":
                    if (parts.Count > 0)
                    {
                        parts.RemoveAt(parts.Count - 1);
                    }

                    break;
                default:
                    parts.Add(part);
                    break;
            }
        }

        return "/" + string.Join('/', parts);
    }

    /// <summary>
    /// Writes a tar of what <paramref name="patterns"/> name, as download_begin finds it. The last part of a pattern may
    /// hold * and ?. Links go as links.
    /// </summary>
    /// <exception cref="FakeRexException">Nothing matches a pattern, or a directory matches without recursive.</exception>
    internal (byte[] Tar, long Roots, long Entries, long Size) WriteTar(
        IReadOnlyList<string> patterns, bool recursive, string workingDirectory)
    {
        lock (gate)
        {
            List<FakeRexFile> roots = [];
            foreach (var pattern in patterns)
            {
                var path = Resolve(pattern, workingDirectory);
                var parent = Parent(path);
                var name = path[(path.LastIndexOf('/') + 1)..];
                var matches = name.AsSpan().IndexOfAny('*', '?') >= 0
                    ? Children(parent).Where(child => Matches(name, Name(child.Path))).ToList()
                    : files.TryGetValue(path, out var file) ? [file] : [];

                if (matches.Count == 0)
                {
                    throw FakeRexException.NotFound("path", pattern);
                }

                if (!recursive && matches.FirstOrDefault(match => match.Kind == FakeRexFileKind.Directory) is { } directory)
                {
                    throw FakeRexException.BadRequest($"{directory.Path} is a directory; copy it recursively");
                }

                roots.AddRange(matches);
            }

            using var tar = new MemoryStream();
            long entries = 0, size = 0;
            using (var writer = new TarWriter(tar, TarEntryFormat.Pax, leaveOpen: true))
            {
                foreach (var root in roots)
                {
                    Write(root, Name(root.Path));
                }

                void Write(FakeRexFile file, string entryName)
                {
                    entries++;
                    var entry = file.Kind switch
                    {
                        FakeRexFileKind.Directory => new PaxTarEntry(TarEntryType.Directory, entryName + "/"),
                        FakeRexFileKind.Link => new PaxTarEntry(TarEntryType.SymbolicLink, entryName) { LinkName = file.LinkTarget! },
                        _ => new PaxTarEntry(TarEntryType.RegularFile, entryName)
                        {
                            DataStream = new MemoryStream(Encoding.UTF8.GetBytes(file.Content ?? string.Empty)),
                        },
                    };
                    entry.Mode = file.Mode;
                    entry.ModificationTime = file.ModifiedAt;
                    size += entry.DataStream?.Length ?? 0;
                    writer.WriteEntry(entry);

                    if (file.Kind == FakeRexFileKind.Directory)
                    {
                        foreach (var child in Children(file.Path))
                        {
                            Write(child, $"{entryName}/{Name(child.Path)}");
                        }
                    }
                }
            }

            return (tar.ToArray(), roots.Count, entries, size);
        }
    }

    /// <summary>
    /// Takes an upload's tar into <paramref name="destination"/> by cp's rules, as the fs block does, or changes nothing.
    /// </summary>
    /// <returns>Null when the files are in place, or why the tar broke a rule.</returns>
    internal string? ReadTar(byte[] tar, string destination, long roots, long entries)
    {
        if (tar.Length < EndMarkerLength || tar.AsSpan(tar.Length - EndMarkerLength).ContainsAnyExcept((byte)0))
        {
            return "the tar has no end marker";
        }

        List<(string Name, FakeRexFile File)> received = [];
        try
        {
            using var reader = new TarReader(new MemoryStream(tar));
            while (reader.GetNextEntry(copyData: true) is { } entry)
            {
                var name = entry.Name.TrimEnd('/');
                if (name.Length == 0 || name.StartsWith('/') || name.Split('/').Any(part => part is "" or "." or ".."))
                {
                    return $"{entry.Name} isn't a plain relative path";
                }

                if (received.Any(item => item.Name == name))
                {
                    return $"{name} appears twice";
                }

                if (received.FirstOrDefault(item => name.StartsWith(item.Name + "/", StringComparison.Ordinal)) is { Name: not null } holder
                    && holder.File.Kind != FakeRexFileKind.Directory)
                {
                    return $"{name} would be written through {holder.Name}";
                }

                if (name.Contains('/', StringComparison.Ordinal) && !received.Any(item => item.Name == Parent("/" + name)[1..]))
                {
                    return $"{name} comes before its directory";
                }

                var kind = entry.EntryType switch
                {
                    TarEntryType.Directory => FakeRexFileKind.Directory,
                    TarEntryType.SymbolicLink => FakeRexFileKind.Link,
                    TarEntryType.RegularFile or TarEntryType.V7RegularFile => FakeRexFileKind.File,
                    _ => (FakeRexFileKind)(-1),
                };

                if (!Enum.IsDefined(kind))
                {
                    return $"{name} is a {entry.EntryType}";
                }

                var content = entry.DataStream is { } data ? new StreamReader(data, Encoding.UTF8).ReadToEnd() : null;
                received.Add((name, new(name, kind, kind == FakeRexFileKind.File ? content ?? string.Empty : null,
                    kind == FakeRexFileKind.Link ? entry.LinkName : null, entry.Mode, entry.ModificationTime)));
            }
        }
        catch (Exception ex) when (ex is InvalidDataException or FormatException or EndOfStreamException)
        {
            return $"the tar is malformed: {ex.Message}";
        }

        var rootNames = received.Select(item => item.Name.Split('/')[0]).Distinct(StringComparer.Ordinal).ToList();
        if (rootNames.Count != roots || received.Count != entries)
        {
            return $"the tar holds {rootNames.Count} roots and {received.Count} entries, not the {roots} and {entries} announced";
        }

        lock (gate)
        {
            // Sources go inside an existing directory; otherwise the one source takes the destination's name.
            Func<string, string> place;
            if (files.GetValueOrDefault(destination) is { Kind: FakeRexFileKind.Directory })
            {
                place = name => $"{destination.TrimEnd('/')}/{name}";
            }
            else if (rootNames.Count == 1 && files.GetValueOrDefault(Parent(destination)) is { Kind: FakeRexFileKind.Directory })
            {
                place = name => destination + name[rootNames[0].Length..];
            }
            else
            {
                return $"{destination} isn't a directory";
            }

            var placed = received.Select(item => item.File with { Path = place(item.Name) }).ToList();
            if (placed.FirstOrDefault(file => files.GetValueOrDefault(file.Path) is { } existing
                && (existing.Kind == FakeRexFileKind.Directory) != (file.Kind == FakeRexFileKind.Directory)) is { } mismatch)
            {
                return $"{mismatch.Path} would turn from a {files[mismatch.Path].Kind} into a {mismatch.Kind}";
            }

            foreach (var file in placed)
            {
                files[file.Path] = file;
            }

            return null;
        }
    }

    private FakeRexFile Add(FakeRexFile file)
    {
        lock (gate)
        {
            for (var parent = Parent(file.Path); !files.ContainsKey(parent); parent = Parent(parent))
            {
                files[parent] = new(parent, FakeRexFileKind.Directory, null, null, DirectoryMode, DefaultModifiedAt);
            }

            files[file.Path] = file;
            return file;
        }
    }

    private List<FakeRexFile> Children(string directory)
        => [.. files.Values.Where(file => file.Path != "/" && Parent(file.Path) == directory)];

    /// <summary>The folder that holds <paramref name="path"/>, an absolute path; / for / itself.</summary>
    public static string ParentOf(string path) => Parent(Resolve(path));

    /// <summary>
    /// Renames what's at <paramref name="path"/>, and everything under it, to <paramref name="newName"/> in the same folder,
    /// as the file browser's rename does: it never replaces another item.
    /// </summary>
    /// <exception cref="FakeRexException">Nothing is at <paramref name="path"/>, or something already has the new name.</exception>
    public void Rename(string path, string newName)
    {
        var from = Resolve(path);
        var to = Parent(from) is "/" ? "/" + newName : $"{Parent(from)}/{newName}";
        lock (gate)
        {
            if (from == "/" || !files.ContainsKey(from))
            {
                throw FakeRexException.NotFound("file", from);
            }

            if (files.ContainsKey(to))
            {
                throw new FakeRexException("conflict", 409, $"\"{to}\" already exists");
            }

            foreach (var moved in files.Keys.Where(key => key == from || key.StartsWith(from + "/", StringComparison.Ordinal)).ToList())
            {
                var file = files[moved];
                files.Remove(moved);
                files[to + moved[from.Length..]] = file with { Path = to + moved[from.Length..] };
            }
        }
    }

    private static string Parent(string path) => path.LastIndexOf('/') is > 0 and var slash ? path[..slash] : "/";

    private static string Name(string path) => path[(path.LastIndexOf('/') + 1)..];

    private static bool Matches(string pattern, string name)
        => Regex.IsMatch(name, "^" + Regex.Escape(pattern).Replace(@"\*", ".*", StringComparison.Ordinal).Replace(@"\?", ".", StringComparison.Ordinal) + "$");
}
