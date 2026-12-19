namespace Devlead.Rex.Client.Tests.Unit.Files;

public class RexFileCopierTests
{
    [Test]
    public async Task CopyToAsync_Uses_The_Api_And_Falls_Back_To_Rex_Cp()
    {
        // Given
        using var temp = new TempDirectory();
        var source = temp.AddFile("notes.txt", "hello");

        async Task<object> CopyAsync(bool forceCli, Func<IServiceCollection, IServiceCollection>? configure = null)
        {
            var (copier, server, runner) = ServiceProviderFixture.GetRequiredService<IRexFileCopier, FakeRexServer, FakeRexCliRunner>(configure);
            var result = await copier.CopyToAsync([source], "~", new RexCopyOptions(ForceCli: forceCli));
            return new { result, Transfers = server.Transfers.Count, CliRuns = runner.Invocations.Count, Copied = server.FileSystem.Get("~/notes.txt")?.Content };
        }

        // When
        var results = new
        {
            Reachable = await CopyAsync(forceCli: false),
            Forced = await CopyAsync(forceCli: true),
            Unreachable = await CopyAsync(forceCli: false, services => services.AddFakeRexServer(fake => fake.Reachable = false)),
        };

        // Then
        await Verify(results);
    }

    [Test]
    public async Task CopyToAsync_Falls_Back_To_Rex_Cp_For_A_Network_Plugin_Address()
    {
        // Given
        using var temp = new TempDirectory();
        var (copier, server, runner) = ServiceProviderFixture.GetRequiredService<IRexFileCopier, FakeRexServer, FakeRexCliRunner>();
        var source = temp.AddFile("notes.txt", "hello");

        // When
        var result = await copier.CopyToAsync([source], "~", new RexCopyOptions(Host: "foo://studio"));

        // Then
        await Verify(new { result, Transfers = server.Transfers.Count, runner.Invocations, Copied = server.FileSystem.Get("~/notes.txt")?.Content })
            .ScrubLinesWithReplace(temp.Scrub);
    }

    [Test]
    public async Task CopyToAsync_Does_Not_Fall_Back_When_The_Copy_Fails()
    {
        // Given
        using var temp = new TempDirectory();
        var (copier, server, runner) = ServiceProviderFixture.GetRequiredService<IRexFileCopier, FakeRexServer, FakeRexCliRunner>();
        server.FailStreams(4006, "data stream broke a rule");
        var source = temp.AddFile("notes.txt", "hello");

        // When
        Task Copy() => copier.CopyToAsync([source], "~");

        // Then
        await ThrowsTask(Copy).IgnoreStackTrace();
        await Assert.That(runner.Invocations).IsEmpty();
    }
}
