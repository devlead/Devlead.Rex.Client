namespace Devlead.Rex.Client.Tests.Unit.Api;

public class RexHostResolverTests
{
    [Test]
    public async Task ResolveAsync_Finds_Local_Labels_And_Addresses()
    {
        // Given
        var (resolver, server) = ServiceProviderFixture.GetRequiredService<RexHostResolver, FakeRexServer>();
        server.AddHost("Rex Angus", "rex-angus.example.ts.net");
        string?[] hosts = [null, "", "Rex Angus", "rex angus", "https://rex-other.example.ts.net:8443", "rex-bare.example.ts.net"];

        // When
        List<string> results = [];
        foreach (var host in hosts)
        {
            var endpoint = await resolver.ResolveAsync(host, CancellationToken.None);
            results.Add($"{host ?? "null"} => {endpoint.DisplayName}: {endpoint}");
        }

        // Then
        await Verify(results);
    }

    [Test]
    public async Task ResolveAsync_Fails_For_An_Unknown_Label()
    {
        // Given
        var resolver = ServiceProviderFixture.GetRequiredService<RexHostResolver>();

        // When
        Task Resolve() => resolver.ResolveAsync("Rex Nowhere", CancellationToken.None);

        // Then
        await ThrowsTask(Resolve).IgnoreStackTrace();
    }

    [Test]
    public async Task ResolveAsync_Fails_For_A_Host_Without_A_Usable_Endpoint()
    {
        // Given
        var (resolver, server) = ServiceProviderFixture.GetRequiredService<RexHostResolver, FakeRexServer>();
        server.AddHost("Rex Odd", "tcp://10.0.0.1:7000");

        // When
        Task Resolve() => resolver.ResolveAsync("Rex Odd", CancellationToken.None);

        // Then
        await ThrowsTask(Resolve).IgnoreStackTrace();
    }

    [Test]
    public async Task ResolveAsync_Names_The_Network_Plugin_A_Host_Needs()
    {
        // Given
        var (resolver, server) = ServiceProviderFixture.GetRequiredService<RexHostResolver, FakeRexServer>();
        server.AddHost("Studio", "foo://studio");

        // When
        Task ResolveLabel() => resolver.ResolveAsync("Studio", CancellationToken.None);
        Task ResolveAddress() => resolver.ResolveAsync("foo://studio", CancellationToken.None);

        // Then
        await Verify(new
        {
            Label = (await Assert.ThrowsAsync<RexProtocolException>(ResolveLabel))!.Message,
            Address = (await Assert.ThrowsAsync<RexProtocolException>(ResolveAddress))!.Message,
        });
    }

    [Test]
    public async Task ResolveAsync_Fails_Without_A_Local_Server()
    {
        // Given
        var resolver = ServiceProviderFixture.GetRequiredService<RexHostResolver>(
            services => services.AddSingleton(new RexEnvironment("block:1", null)));

        // When
        Task Resolve() => resolver.ResolveAsync(null, CancellationToken.None);

        // Then
        await ThrowsTask(Resolve).IgnoreStackTrace();
    }
}
