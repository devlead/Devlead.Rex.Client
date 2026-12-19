namespace Devlead.Rex.Client.Tests.Unit.Api;

public class RexApiRexClientTerminalTests
{
    [Test]
    public async Task SendInputAsync_Sends_Every_Part_In_One_Call()
    {
        // Given
        var (factory, server) = ServiceProviderFixture.GetRequiredService<IRexClientFactory, FakeRexServer>();
        await using var client = await factory.CreateAsync(forceCli: false, CancellationToken.None);

        // When
        await client.SendInputAsync(
            server.HostBlock,
            [new RexInput.Text("echo "), .. RexInput.Submit("hello"), new RexInput.Key("ctrl+c")],
            CancellationToken.None);

        // Then
        await Verify(new { Text = server.TerminalText(server.HostBlock), server.Calls });
    }

    [Test]
    public async Task SendInputAsync_Needs_Revision_41_And_Sends_Nothing_Before()
    {
        // Given
        var (factory, server) = ServiceProviderFixture.GetRequiredService<IRexClientFactory, FakeRexServer>(
            services => services.AddFakeRexServer(fake => fake.ApiRevision = 31));
        await using var client = await factory.CreateAsync(forceCli: false, CancellationToken.None);

        // When
        var supported = await client.SupportsAsync(RexApiFeature.TerminalInput, CancellationToken.None);
        Task Send() => client.SendInputAsync(server.HostBlock, RexInput.Submit("hello"), CancellationToken.None);

        // Then
        await ThrowsTask(Send)
            .IgnoreStackTrace()
            .AppendValue("supported", supported)
            .AppendValue("calls", server.Calls);
    }

    [Test]
    public async Task SendInputAsync_Names_A_Setting_That_Keeps_The_Revision_Too_Low()
    {
        // Given
        var (factory, server) = ServiceProviderFixture.GetRequiredService<IRexClientFactory, FakeRexServer>(
            services => services.AddSingleton(new RexClientOptions { Revision = new RexApiRevision.Exact(31) }));
        await using var client = await factory.CreateAsync(forceCli: false, CancellationToken.None);

        // When
        Task Send() => client.SendInputAsync(server.HostBlock, RexInput.Submit("hello"), CancellationToken.None);

        // Then
        await ThrowsTask(Send).IgnoreStackTrace();
    }

    [Test]
    public async Task CaptureAsync_Reads_The_Whole_Terminal_On_Revision_31()
    {
        // Given
        var (factory, server) = ServiceProviderFixture.GetRequiredService<IRexClientFactory, FakeRexServer>(
            services => services.AddFakeRexServer(fake => fake.ApiRevision = 31));
        await using var client = await factory.CreateAsync(forceCli: false, CancellationToken.None);
        server.SetTerminalText(server.HostBlock, "$ dotnet --version\n11.0.100\n$ ");

        // When
        var text = await client.CaptureAsync(server.HostBlock, null, CancellationToken.None);

        // Then
        await Verify(new { text, server.Calls });
    }

    [Test]
    public async Task CaptureAsync_With_An_Area_Needs_Revision_41()
    {
        // Given
        var (factory, server) = ServiceProviderFixture.GetRequiredService<IRexClientFactory, FakeRexServer>(
            services => services.AddFakeRexServer(fake => fake.ApiRevision = 31));
        await using var client = await factory.CreateAsync(forceCli: false, CancellationToken.None);

        // When
        Task Capture() => client.CaptureAsync(
            server.HostBlock, new RexCapture(Area: new RexCaptureArea.LiveScreen()), CancellationToken.None);

        // Then
        await ThrowsTask(Capture).IgnoreStackTrace().AppendValue("calls", server.Calls);
    }

    [Test]
    public async Task CaptureAsync_Sends_The_Area()
    {
        // Given
        var (factory, server) = ServiceProviderFixture.GetRequiredService<IRexClientFactory, FakeRexServer>();
        await using var client = await factory.CreateAsync(forceCli: false, CancellationToken.None);

        // When
        foreach (var area in (RexCaptureArea[])
            [
                new RexCaptureArea.LiveScreen(),
                new RexCaptureArea.UpToCursor(),
                new RexCaptureArea.Cells(new RexCell.At(RexCellOrigin.Screen, 0, 10), new RexCell.Cursor()),
                new RexCaptureArea.Cells(null, new RexCell.At(RexCellOrigin.History, 79, 4)),
            ])
        {
            await client.CaptureAsync(server.HostBlock, new RexCapture(Trim: false, Unwrap: true, Area: area), CancellationToken.None);
        }

        // Then
        await Verify(server.Calls.Where(call => call.Method is TerminalFormatRequest.MethodName or BlockMethodRequest<TerminalFormatResponse>.MethodName));
    }

    [Test]
    public async Task CaptureAsync_Reads_A_Long_Capture_In_Parts()
    {
        // Given
        var (factory, server) = ServiceProviderFixture.GetRequiredService<IRexClientFactory, FakeRexServer>(
            services => services.AddFakeRexServer(fake => fake.ReplyBytes = 8));
        await using var client = await factory.CreateAsync(forceCli: false, CancellationToken.None);
        const string Expected = "héllo wörld ✓\nline twö\n";
        server.SetTerminalText(server.HostBlock, Expected);

        // When
        var text = await client.CaptureAsync(server.HostBlock, null, CancellationToken.None);

        // Then
        await Assert.That(text).IsEqualTo(Expected);
        await Verify(server.Calls.Select(call => call.Method));
    }
}
