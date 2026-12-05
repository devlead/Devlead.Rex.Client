using System.Formats.Tar;

namespace Devlead.Rex.Client.Tests.Unit.Files;

public class TarBuilderTests
{
    [Test]
    public async Task WriteAsync_Sends_Directories_Before_Their_Contents_With_Modes_And_Times()
    {
        // Given
        using var temp = new TempDirectory();
        temp.AddFile("tree/b.txt", "bee");
        temp.AddFile("tree/a dir/c.txt", "sea");
        temp.AddDirectory("tree/empty");
        temp.AddDirectory("tree");
        temp.AddFile("single.txt", "one");
        var plan = TarBuilder.Plan([temp["tree"], temp["single.txt"]], recursive: true);

        // When
        using var tar = new MemoryStream();
        await TarBuilder.WriteAsync(plan, tar, CancellationToken.None);

        // Then
        var bytes = tar.ToArray();
        await Verify(new
        {
            plan.Roots,
            plan.Entries,
            plan.Size,
            EndsWithEndMarker = bytes.AsSpan(bytes.Length - 1024).IndexOfAnyExcept((byte)0) < 0,
            Tar = await ReadAsync(bytes),
        });
    }

    [Test]
    public async Task Plan_Refuses_What_Cp_Refuses()
    {
        // Given
        using var temp = new TempDirectory();
        temp.AddFile("tree/a.txt", "a");
        temp.AddFile("other/tree", "same name");
        string[][] cases =
        [
            [],
            [temp["missing.txt"]],
            [temp["tree"]],
            [temp["tree/a.txt"], temp["other/tree"], temp["tree"]],
        ];

        // When
        var results = cases.Select(sources =>
        {
            try
            {
                return $"{TarBuilder.Plan(sources, recursive: sources.Length > 2).Entries} entries";
            }
            catch (Exception ex) when (ex is ArgumentException or IOException)
            {
                return $"{ex.GetType().Name}: {temp.Scrub(ex.Message)}";
            }
        });

        // Then
        await Verify(results);
    }

    private static async Task<List<string>> ReadAsync(byte[] tar)
    {
        List<string> entries = [];
        await using var reader = new TarReader(new MemoryStream(tar));
        while (await reader.GetNextEntryAsync(copyData: true) is { } entry)
        {
            var content = entry.DataStream is { } data ? await new StreamReader(data).ReadToEndAsync() : null;
            entries.Add($"{entry.Format} {entry.EntryType} {entry.Name} {Convert.ToString((int)entry.Mode, 8)} {entry.ModificationTime:O} {content}".TrimEnd());
        }

        return entries;
    }
}
