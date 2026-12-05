namespace Devlead.Rex.Client.Tests.Unit.Files;

public class RexCliFileCopierTests
{
    [Test]
    public async Task CopyToAsync_Runs_Rex_Cp_With_The_Options()
    {
        // Given
        using var temp = new TempDirectory();
        var (copier, server, runner) = ServiceProviderFixture.GetRequiredService<RexCliFileCopier, FakeRexServer, FakeRexCliRunner>();
        temp.AddFile("tree/a.txt", "a");

        // When
        var result = await copier.CopyToAsync(
            [temp["tree"]], "~/inbox", new RexCopyOptions(Host: "Rex Angus", Recursive: true, Session: "work"));

        // Then
        await Verify(new { result, runner.Invocations, Files = server.FileSystem.Files.Where(file => file.Path.StartsWith("/home/rex/inbox", StringComparison.Ordinal)) })
            .ScrubLinesWithReplace(temp.Scrub);
    }

    [Test]
    public async Task CopyFromAsync_Runs_Rex_Cp_With_Remote_Paths()
    {
        // Given
        using var temp = new TempDirectory();
        var (copier, server, runner) = ServiceProviderFixture.GetRequiredService<RexCliFileCopier, FakeRexServer, FakeRexCliRunner>();
        server.FileSystem.AddFile("~/notes.txt", "hello");

        // When
        var result = await copier.CopyFromAsync(["notes.txt"], temp.Path);

        // Then
        await Verify(new { result, runner.Invocations, Local = temp.Describe() }).ScrubLinesWithReplace(temp.Scrub);
    }

    [Test]
    public async Task CopyFromAsync_Fails_When_Rex_Cp_Fails()
    {
        // Given
        using var temp = new TempDirectory();
        var copier = ServiceProviderFixture.GetRequiredService<RexCliFileCopier>();

        // When
        Task Copy() => copier.CopyFromAsync(["nope.txt"], temp.Path);

        // Then
        await ThrowsTask(Copy).IgnoreStackTrace().ScrubLinesWithReplace(temp.Scrub);
    }
}
