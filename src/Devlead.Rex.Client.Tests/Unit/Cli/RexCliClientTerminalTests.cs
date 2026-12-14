namespace Devlead.Rex.Client.Tests.Unit.Cli;

public class RexCliClientTerminalTests
{
    [Test]
    public async Task SendInputAsync_And_CaptureAsync_Run_Rex_Block_Call()
    {
        // Given
        var (factory, server, runner) = ServiceProviderFixture.GetRequiredService<IRexClientFactory, FakeRexServer, FakeRexCliRunner>(
            services => services.AddFakeRexServer(fake => fake.ReplyBytes = 6));
        await using var client = await factory.CreateAsync(forceCli: true, CancellationToken.None);

        // When
        await client.SendInputAsync(server.HostBlock, RexInput.Submit("echo hi"), CancellationToken.None);
        var text = await client.CaptureAsync(
            server.HostBlock, new RexCapture(Area: new RexCaptureArea.UpToCursor()), CancellationToken.None);

        // Then
        await Verify(new { text, runner.Invocations, server.Calls });
    }

    [Test]
    public async Task SendInputAsync_Checks_The_Servers_Revision_Once()
    {
        // Given
        var (factory, server, runner) = ServiceProviderFixture.GetRequiredService<IRexClientFactory, FakeRexServer, FakeRexCliRunner>(
            services => services.AddFakeRexServer(fake => fake.ApiRevision = 31));
        await using var client = await factory.CreateAsync(forceCli: true, CancellationToken.None);

        // When
        var text = await client.CaptureAsync(server.HostBlock, null, CancellationToken.None);
        Task Send() => client.SendInputAsync(server.HostBlock, RexInput.Submit("echo hi"), CancellationToken.None);

        // Then
        await ThrowsTask(Send)
            .IgnoreStackTrace()
            .AppendValue("text", text)
            .AppendValue("invocations", runner.Invocations);
    }
}
