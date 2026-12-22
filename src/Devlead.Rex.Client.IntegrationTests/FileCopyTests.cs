namespace Devlead.Rex.Client.IntegrationTests;

[RequiresRex]
[SharesMachineWithRex]
public class FileCopyTests
{
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task A_Folder_Copied_To_The_Host_And_Back_Is_Unchanged(bool forceCli, CancellationToken cancellationToken)
    {
        // Given
        var root = Directory.CreateTempSubdirectory("rexclient-it-");
        try
        {
            var source = Directory.CreateDirectory(Path.Combine(root.FullName, "source"));
            await File.WriteAllTextAsync(Path.Combine(source.FullName, "hello.txt"), "Hello Rex", cancellationToken);
            Directory.CreateDirectory(Path.Combine(source.FullName, "nested"));
            await File.WriteAllBytesAsync(Path.Combine(source.FullName, "nested", "data.bin"), [.. Enumerable.Range(0, 70_000).Select(i => (byte)i)], cancellationToken);
            var remote = Directory.CreateDirectory(Path.Combine(root.FullName, "remote")).FullName;
            var back = Directory.CreateDirectory(Path.Combine(root.FullName, "back")).FullName;
            var copier = LiveRex.Get<IRexFileCopier>();
            var options = new RexCopyOptions(Recursive: true, ForceCli: forceCli);

            // When
            await copier.CopyToAsync([source.FullName], remote, options, cancellationToken);
            await copier.CopyFromAsync([Path.Combine(remote, "source")], back, options, cancellationToken);

            // Then
            await Assert.That(await File.ReadAllTextAsync(Path.Combine(back, "source", "hello.txt"), cancellationToken)).IsEqualTo("Hello Rex");
            await Assert.That(await File.ReadAllBytesAsync(Path.Combine(back, "source", "nested", "data.bin"), cancellationToken))
                .IsEquivalentTo(await File.ReadAllBytesAsync(Path.Combine(source.FullName, "nested", "data.bin"), cancellationToken));
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }
}
