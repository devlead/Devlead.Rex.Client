using System.Formats.Tar;

namespace Devlead.Rex.Client.Tests.Unit.Files;

public class TarExtractorTests
{
    private static readonly TarLimits Generous = new(Roots: 10, Entries: 10, Size: 1000);

    [Test]
    public async Task ExtractAsync_Unpacks_Files_And_Directories()
    {
        // Given
        using var temp = new TempDirectory();
        var tar = Tar(Directory("tree/"), File("tree/a.txt", "a"), Directory("tree/sub/"), File("tree/sub/b.txt", "b"), File("top.txt", "top"));

        // When
        var roots = await TarExtractor.ExtractAsync(new MemoryStream(tar), temp["staging"], Generous, CancellationToken.None);

        // Then
        await Verify(new { roots, Local = temp.Describe() });
    }

    [Test]
    [Arguments("absolute")]
    [Arguments("parent")]
    [Arguments("dot")]
    [Arguments("duplicate")]
    [Arguments("hard link")]
    [Arguments("fifo")]
    [Arguments("no end marker")]
    [Arguments("too many entries")]
    [Arguments("too many bytes")]
    [Arguments("not a tar")]
    public async Task ExtractAsync_Refuses_A_Hostile_Tar(string hostile)
    {
        // Given
        using var temp = new TempDirectory();
        var (tar, limits) = hostile switch
        {
            "absolute" => (Tar(File("/etc/passwd", "x")), Generous),
            "parent" => (Tar(File("../escape.txt", "x")), Generous),
            "dot" => (Tar(File("a/./b.txt", "x")), Generous),
            "duplicate" => (Tar(File("a.txt", "1"), File("a.txt", "2")), Generous),
            "hard link" => (Tar(File("a.txt", "1"), new PaxTarEntry(TarEntryType.HardLink, "b.txt") { LinkName = "a.txt" }), Generous),
            "fifo" => (Tar(new PaxTarEntry(TarEntryType.Fifo, "pipe")), Generous),
            "no end marker" => (Tar(File("a.txt", "a"))[..^1024], Generous),
            "too many entries" => (Tar(File("a.txt", "a"), File("b.txt", "b")), new TarLimits(2, 1, 1000)),
            "too many bytes" => (Tar(File("a.txt", "four")), new TarLimits(1, 1, 3)),
            _ => (Encoding.ASCII.GetBytes(new string('x', 1536)), Generous),
        };

        // When
        Task Extract() => TarExtractor.ExtractAsync(new MemoryStream(tar), temp["staging"], limits, CancellationToken.None);

        // Then
        await ThrowsTask(Extract).IgnoreStackTrace().ScrubLinesWithReplace(temp.Scrub);
    }

    [Test]
    public async Task ExtractAsync_Refuses_To_Write_Through_A_Link_In_The_Tar()
    {
        // Given
        using var temp = new TempDirectory();
        var tar = Tar(new PaxTarEntry(TarEntryType.SymbolicLink, "out") { LinkName = temp.Path }, File("out/escape.txt", "x"));

        // When
        Task Extract() => TarExtractor.ExtractAsync(new MemoryStream(tar), temp["staging"], Generous, CancellationToken.None);

        // Then
        await ThrowsTask(Extract).IgnoreStackTrace();
        await Assert.That(System.IO.File.Exists(temp["escape.txt"])).IsFalse();
    }

    [Test]
    public async Task Commit_Follows_Cps_Rules()
    {
        // Given
        using var temp = new TempDirectory();
        temp.AddFile("into/tree/kept.txt", "kept");
        temp.AddFile("into/tree/a.txt", "replaced");
        temp.AddDirectory("mismatch/tree.txt");

        async Task<string> CommitAsync(string destination, params PaxTarEntry[] entries)
        {
            var staging = TarExtractor.StagingDirectory(destination);
            try
            {
                var roots = await TarExtractor.ExtractAsync(new MemoryStream(Tar(entries)), staging, Generous, CancellationToken.None);
                TarExtractor.Commit(staging, roots, destination);
                return "ok";
            }
            catch (IOException ex)
            {
                return temp.Scrub(ex.Message);
            }
            finally
            {
                TarExtractor.Clean(staging);
            }
        }

        // When
        var results = new
        {
            Merged = await CommitAsync(temp["into"], Directory("tree/"), File("tree/a.txt", "a"), File("tree/new.txt", "new")),
            Renamed = await CommitAsync(temp["renamed.txt"], File("tree.txt", "renamed")),
            Mismatch = await CommitAsync(temp["mismatch"], File("tree.txt", "not a directory")),
            TwoIntoAFile = await CommitAsync(temp["absent"], File("a.txt", "a"), File("b.txt", "b")),
            NotADirectory = await CommitAsync(temp["absent"] + Path.DirectorySeparatorChar, File("a.txt", "a")),
        };

        // Then
        await Verify(new { results, Local = temp.Describe() });
    }

    private static PaxTarEntry File(string name, string content) => new(TarEntryType.RegularFile, name)
    {
        DataStream = new MemoryStream(Encoding.UTF8.GetBytes(content)),
        ModificationTime = TempDirectory.ModifiedAt,
        Mode = (UnixFileMode)0x1A4,
    };

    private static PaxTarEntry Directory(string name) => new(TarEntryType.Directory, name)
    {
        ModificationTime = TempDirectory.ModifiedAt,
        Mode = (UnixFileMode)0x1ED,
    };

    private static byte[] Tar(params PaxTarEntry[] entries)
    {
        using var tar = new MemoryStream();
        using (var writer = new TarWriter(tar, TarEntryFormat.Pax, leaveOpen: true))
        {
            foreach (var entry in entries)
            {
                writer.WriteEntry(entry);
            }
        }

        return tar.ToArray();
    }
}
