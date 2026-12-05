namespace Devlead.Rex.Client.Tests.Unit.Files;

public class RexApiFileCopierTests
{
    [Test]
    public async Task CopyToAsync_Puts_A_File_Into_A_Directory()
    {
        // Given
        using var temp = new TempDirectory();
        var (copier, server) = ServiceProviderFixture.GetRequiredService<RexApiFileCopier, FakeRexServer>();
        server.FileSystem.AddDirectory("~/inbox");
        var source = temp.AddFile("notes.txt", "hello");

        // When
        var result = await copier.CopyToAsync([source], "inbox");

        // Then
        await Verify(new { result, Inbox = server.FileSystem.Files.Where(InInbox), server.Transfers, server.FsBlocks, server.Calls })
            .ScrubLinesWithReplace(temp.Scrub);
    }

    [Test]
    public async Task CopyToAsync_Renames_A_Single_Source()
    {
        // Given
        using var temp = new TempDirectory();
        var (copier, server) = ServiceProviderFixture.GetRequiredService<RexApiFileCopier, FakeRexServer>();
        server.FileSystem.AddFile("~/inbox/renamed.txt", "old");
        var source = temp.AddFile("notes.txt", "new");

        // When
        var result = await copier.CopyToAsync([source], "~/inbox/renamed.txt");

        // Then
        await Verify(new { result, Inbox = server.FileSystem.Files.Where(InInbox), server.Transfers });
    }

    [Test]
    public async Task CopyToAsync_Merges_A_Directory_Recursively()
    {
        // Given
        using var temp = new TempDirectory();
        var (copier, server) = ServiceProviderFixture.GetRequiredService<RexApiFileCopier, FakeRexServer>();
        server.FileSystem.AddFile("~/inbox/kept.txt", "not sent, so kept");
        server.FileSystem.AddFile("~/inbox/a.txt", "replaced");
        temp.AddFile("inbox/a.txt", "a");
        temp.AddFile("inbox/sub dir/b.txt", "b");
        temp.AddDirectory("inbox/empty");

        // When
        var result = await copier.CopyToAsync([temp["inbox"]], "~", new RexCopyOptions(Recursive: true));

        // Then
        await Verify(new { result, Inbox = server.FileSystem.Files.Where(InInbox), server.Transfers });
    }

    [Test]
    public async Task CopyToAsync_Needs_Recursive_For_A_Directory()
    {
        // Given
        using var temp = new TempDirectory();
        var (copier, server) = ServiceProviderFixture.GetRequiredService<RexApiFileCopier, FakeRexServer>();
        temp.AddFile("inbox/a.txt", "a");

        // When
        Task Copy() => copier.CopyToAsync([temp["inbox"]], "~");

        // Then
        await ThrowsTask(Copy).IgnoreStackTrace().ScrubLinesWithReplace(temp.Scrub);
        await Assert.That(server.Calls).IsEmpty();
    }

    [Test]
    public async Task CopyToAsync_Fails_With_Policy_When_A_File_Would_Replace_A_Directory()
    {
        // Given
        using var temp = new TempDirectory();
        var (copier, server) = ServiceProviderFixture.GetRequiredService<RexApiFileCopier, FakeRexServer>();
        server.FileSystem.AddDirectory("~/inbox/notes.txt");
        var source = temp.AddFile("notes.txt", "hello");

        // When
        Task Copy() => copier.CopyToAsync([source], "inbox");

        // Then
        await Verify(new { Error = await ErrorAsync(Copy), Inbox = server.FileSystem.Files.Where(InInbox), server.Transfers, server.FsBlocks });
    }

    [Test]
    public async Task CopyToAsync_Fails_With_The_End_Code_The_Server_Sends()
    {
        // Given
        using var temp = new TempDirectory();
        var (copier, server) = ServiceProviderFixture.GetRequiredService<RexApiFileCopier, FakeRexServer>();
        server.FailStreams(4008, "resource exhausted");
        var source = temp.AddFile("notes.txt", "hello");

        // When
        Task Copy() => copier.CopyToAsync([source], "~");

        // Then
        await ThrowsTask(Copy).IgnoreStackTrace();
    }

    [Test]
    public async Task CopyToAsync_Fails_When_The_Server_Rejects_The_Stream()
    {
        // Given
        using var temp = new TempDirectory();
        var (copier, server) = ServiceProviderFixture.GetRequiredService<RexApiFileCopier, FakeRexServer>();
        server.RejectStreams(0x04);
        var source = temp.AddFile("notes.txt", "hello");

        // When
        Task Copy() => copier.CopyToAsync([source], "~");

        // Then
        await ThrowsTask(Copy).IgnoreStackTrace();
        await Assert.That(server.FsBlocks).IsEmpty();
    }

    [Test]
    public async Task CopyToAsync_Creates_A_Session_When_The_Server_Has_None()
    {
        // Given
        using var temp = new TempDirectory();
        var (copier, server) = ServiceProviderFixture.GetRequiredService<RexApiFileCopier, FakeRexServer>();
        server.ListsSession = false;
        var source = temp.AddFile("notes.txt", "hello");

        // When
        await copier.CopyToAsync([source], "~");

        // Then
        await Verify(new { server.CreatedSessions, server.FsBlocks, Methods = server.Calls.Select(call => call.Method) });
    }

    [Test]
    public async Task CopyToAsync_Fails_For_A_Session_The_Server_Lacks()
    {
        // Given
        using var temp = new TempDirectory();
        var (copier, _) = ServiceProviderFixture.GetRequiredService<RexApiFileCopier, FakeRexServer>();
        var source = temp.AddFile("notes.txt", "hello");

        // When
        Task Copy() => copier.CopyToAsync([source], "~", new RexCopyOptions(Session: "work"));

        // Then
        await ThrowsTask(Copy).IgnoreStackTrace();
    }

    [Test]
    public async Task CopyToAsync_Reaches_A_Host_By_Its_Label()
    {
        // Given
        using var temp = new TempDirectory();
        var (copier, server, connector) = ServiceProviderFixture.GetRequiredService<RexApiFileCopier, FakeRexServer, FakeRexStreamConnector>();
        server.AddHost("Rex Remote", "tcp://ignored", "rex-remote.example.ts.net");
        var source = temp.AddFile("notes.txt", "hello");
        List<long> progress = [];

        // When
        await copier.CopyToAsync([source], "~", new RexCopyOptions(Host: "rex remote", Progress: new SyncProgress(progress.Add)));

        // Then
        await Verify(new { connector.Endpoints, Progressed = progress.Count > 0, Sent = progress.LastOrDefault() });
    }

    [Test]
    public async Task CopyFromAsync_Gets_What_A_Pattern_Matches()
    {
        // Given
        using var temp = new TempDirectory();
        var (copier, server) = ServiceProviderFixture.GetRequiredService<RexApiFileCopier, FakeRexServer>();
        server.FileSystem.AddFile("~/logs/a.txt", "a");
        server.FileSystem.AddFile("~/logs/b.txt", "b");
        server.FileSystem.AddFile("~/logs/c.log", "not matched");
        temp.AddFile("a.txt", "replaced");

        // When
        var result = await copier.CopyFromAsync(["logs/*.txt"], temp.Path);

        // Then
        await Verify(new { result, Local = temp.Describe(), server.Transfers, server.FsBlocks }).ScrubLinesWithReplace(temp.Scrub);
    }

    [Test]
    public async Task CopyFromAsync_Gets_A_Directory_Recursively_Under_A_New_Name()
    {
        // Given
        using var temp = new TempDirectory();
        var (copier, server) = ServiceProviderFixture.GetRequiredService<RexApiFileCopier, FakeRexServer>();
        server.FileSystem.AddFile("~/project/src/main.cs", "main");
        server.FileSystem.AddDirectory("~/project/empty");
        server.FileSystem.AddFile("~/project/readme.md", "readme");

        // When
        var result = await copier.CopyFromAsync(["~/project"], temp["copy"], new RexCopyOptions(Recursive: true));

        // Then
        await Verify(new { result, Local = temp.Describe() }).ScrubLinesWithReplace(temp.Scrub);
    }

    [Test]
    public async Task CopyFromAsync_Fails_For_A_Path_The_Server_Lacks()
    {
        // Given
        using var temp = new TempDirectory();
        var (copier, server) = ServiceProviderFixture.GetRequiredService<RexApiFileCopier, FakeRexServer>();

        // When
        Task Copy() => copier.CopyFromAsync(["nope.txt"], temp.Path);

        // Then
        await Verify(new { Error = await ErrorAsync(Copy), Local = temp.Describe(), server.FsBlocks });
    }

    [Test]
    public async Task CopyFromAsync_Fails_With_The_End_Code_The_Server_Sends_And_Changes_Nothing()
    {
        // Given
        using var temp = new TempDirectory();
        var (copier, server) = ServiceProviderFixture.GetRequiredService<RexApiFileCopier, FakeRexServer>();
        server.FileSystem.AddFile("~/notes.txt", "hello");
        server.FailStreams(4006, "data stream broke a rule");

        // When
        Task Copy() => copier.CopyFromAsync(["notes.txt"], temp.Path);

        // Then
        await Verify(new { Error = await ErrorAsync(Copy), Local = temp.Describe(), server.Transfers, server.FsBlocks });
    }

    /// <summary>The type and message of what <paramref name="action"/> throws, to verify with what it left behind.</summary>
    private static async Task<string> ErrorAsync(Func<Task> action)
    {
        try
        {
            await action();
            return "nothing thrown";
        }
        catch (Exception ex)
        {
            return $"{ex.GetType().Name}: {ex.Message}";
        }
    }

    private static bool InInbox(FakeRexFile file) => file.Path.StartsWith(FakeRexFileSystem.Home + "/inbox", StringComparison.Ordinal);
}
