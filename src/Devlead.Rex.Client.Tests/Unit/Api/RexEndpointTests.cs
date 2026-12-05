namespace Devlead.Rex.Client.Tests.Unit.Api;

public class RexEndpointTests
{
    [Test]
    public async Task TryParse_Reads_Named_Pipes_And_Unix_Sockets()
    {
        // Given
        string?[] values =
        [
            "npipe:////./pipe/rex-S-1-12-1-1234",
            "NPIPE:////./pipe/rex",
            "npipe:////./pipe/",
            "unix:///run/user/1000/rex/server.sock",
            "unix://relative/server.sock",
            "/run/user/1000/rex/server.sock",
            "http://localhost:7000",
            string.Empty,
            null,
        ];

        // When
        var results = values.Select(value => RexEndpoint.TryParse(value, out var endpoint)
            ? $"{value} => {endpoint.DisplayName}: {endpoint}"
            : $"{value ?? "null"} => not an endpoint");

        // Then
        await Verify(results);
    }

    [Test]
    public async Task TryParse_Reads_Https_Addresses_And_Tailscale_Names()
    {
        // Given
        string[] values =
        [
            "https://rex-angus.example.ts.net",
            "https://rex-angus.example.ts.net:8443/",
            "HTTPS://Rex.Example.com",
            "rex-angus.example.ts.net",
            "rex-angus",
            "https://",
        ];

        // When
        var results = values.Select(value => RexEndpoint.TryParse(value, out var endpoint)
            ? $"{value} => {endpoint.DisplayName}: {endpoint}"
            : $"{value} => not an endpoint");

        // Then
        await Verify(results);
    }
}
