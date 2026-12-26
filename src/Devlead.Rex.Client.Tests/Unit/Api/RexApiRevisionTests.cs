namespace Devlead.Rex.Client.Tests.Unit.Api;

public class RexApiRevisionTests
{
    private static readonly RexEndpoint Endpoint = new RexEndpoint.NamedPipe("rex-fake");

    [Test]
    public async Task Settings_Name_What_They_Accept()
    {
        // Given
        RexApiRevision[] settings = [new RexApiRevision.Exact(31), new RexApiRevision.Range(31, 35), new RexApiRevision.Negotiate(), RexApiRevision.Default];

        // When
        var described = settings.Select(setting => new
        {
            Setting = setting.ToString(),
            setting.Lowest,
            setting.Highest,
            Accepts30 = setting.Accepts(30),
            Accepts31 = setting.Accepts(31),
            Accepts41 = setting.Accepts(41),
            Accepts57 = setting.Accepts(57),
            Accepts64 = setting.Accepts(64),
            Accepts69 = setting.Accepts(69),
        });

        // Then
        await Verify(described);
    }

    [Test]
    public async Task Settings_Reject_Revisions_This_Library_Does_Not_Speak()
    {
        // Given
        Func<RexApiRevision>[] settings =
        [
            () => new RexApiRevision.Exact(30),
            () => new RexApiRevision.Exact(70),
            () => new RexApiRevision.Range(30, 41),
            () => new RexApiRevision.Range(31, 70),
            () => new RexApiRevision.Range(41, 31),
        ];

        // When
        var errors = settings.Select(create =>
        {
            try
            {
                return $"accepted {create()}";
            }
            catch (ArgumentOutOfRangeException ex)
            {
                return ex.Message;
            }
        });

        // Then
        await Verify(errors);
    }

    [Test]
    public async Task ConnectAsync_Settles_On_A_Revision_The_Setting_Accepts()
    {
        // Given
        RexApiRevision[] settings = [new RexApiRevision.Exact(31), new RexApiRevision.Exact(41), new RexApiRevision.Range(31, 41), new RexApiRevision.Negotiate()];
        (string Server, Action<FakeRexServer> Configure)[] servers =
        [
            ("revision 30", server => server.ApiRevision = 30),
            ("revision 31 (Rex 1.0.1)", server => server.ApiRevision = 31),
            ("revision 41 (Rex 1.0.2-preview.3)", server => server.ApiRevision = 41),
            ("revision 57 (Rex 1.1.0-preview.1)", server => server.ApiRevision = 57),
            ("revision 64 (Rex 1.1.0-preview.2)", server => server.ApiRevision = 64),
            ("revision 69 (Rex 1.1.0-preview.4)", server => server.ApiRevision = 69),
            ("revision 70", server => server.ApiRevision = 70),
            ("answers 70 to anything", server => server.WelcomeRevision = 70),
        ];

        // When
        var results = new List<object>();
        foreach (var setting in settings)
        {
            foreach (var (name, configure) in servers)
            {
                await using var server = new FakeRexServer();
                configure(server);
                string result;
                try
                {
                    await using var client = await RexApiClient.ConnectAsync(
                        new FakeRexStreamConnector(server), Endpoint, new RexConnectOptions("tests", "1.0.0", Revision: setting), CancellationToken.None);
                    result = $"connected at {client.ServerApiRevision}";
                }
                catch (RexProtocolException ex)
                {
                    result = ex.Message;
                }

                results.Add(new { Setting = setting.ToString(), Server = name, Asked = server.HelloRevisions.Single(), Result = result });
            }
        }

        // Then
        await Verify(results);
    }

    [Test]
    public async Task ConnectAsync_Without_A_Setting_Negotiates()
    {
        // Given
        await using var server = new FakeRexServer { ApiRevision = 31 };

        // When
        await using var client = await RexApiClient.ConnectAsync(
            new FakeRexStreamConnector(server), Endpoint, "tests", "1.0.0", CancellationToken.None);

        // Then
        await Verify(new
        {
            Revision = client.Revision.ToString(),
            client.ServerApiRevision,
            server.HelloRevisions,
            Features = RexApiFeature.All.Select(feature => new { feature.Name, feature.Revision, Supported = client.Supports(feature) }),
        });
    }

    [Test]
    public async Task AddRexClient_Passes_The_Setting_To_Every_Connection()
    {
        // Given
        var (factory, server) = ServiceProviderFixture.GetRequiredService<IRexClientFactory, FakeRexServer>(
            services => services.AddSingleton(new RexClientOptions { Revision = new RexApiRevision.Exact(31) }));

        // When
        await using var client = await factory.CreateAsync(forceCli: false, CancellationToken.None);
        var revision = await client.GetApiRevisionAsync(CancellationToken.None);

        // Then
        await Verify(new { client.Transport, revision, server.HelloRevisions });
    }

    [Test]
    public async Task AddRexClient_Configures_The_Options()
    {
        // Given
        var services = new ServiceCollection();

        // When
        services.AddRexClient("tests", options => options.Revision = new RexApiRevision.Range(31, 41));
        services.AddRexClient("tests", options => options.Revision = new RexApiRevision.Exact(41));
        await using var provider = services.BuildServiceProvider();

        // Then
        await Verify(provider.GetRequiredService<RexClientOptions>().Revision.ToString());
    }
}
