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
            "unix:/run/user/1000/rex/server.sock",
            "unix:relative/server.sock",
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

    [Test]
    public async Task TryParse_Reads_Plain_Http_Only_On_The_Loopback()
    {
        // Given: a container's published port, and the addresses it must refuse
        string[] values =
        [
            "http://127.0.0.1:17297",
            "http://127.0.0.1",
            "http://127.1.2.3:7297/",
            "http://localhost:7297",
            "HTTP://LOCALHOST",
            "http://[::1]:7297",
            "http://192.168.1.10:7297",
            "http://rex-angus.example.ts.net:7297",
            "http://0.0.0.0:7297",
            "http://[::]:7297",
            "http://user@127.0.0.1:7297",
            "http://127.0.0.1:7297/api",
        ];

        // When
        var results = values.Select(value => RexEndpoint.TryParse(value, out var endpoint)
            ? $"{value} => {endpoint.DisplayName}: {endpoint}"
            : $"{value} => not an endpoint");

        // Then
        await Verify(results);
    }

    [Test]
    public async Task ConnectAsync_Opens_Plain_Tcp_To_A_Loopback_Http_Endpoint()
    {
        // Given
        using var listener = new System.Net.Sockets.TcpListener(System.Net.IPAddress.Loopback, 0);
        listener.Start();
        var port = ((System.Net.IPEndPoint)listener.LocalEndpoint).Port;
        var accepted = listener.AcceptTcpClientAsync();

        // When
        await using var stream = await new RexStreamConnector().ConnectAsync(new RexEndpoint.Http("127.0.0.1", port), CancellationToken.None);
        using var server = await accepted;
        await stream.WriteAsync("GET"u8.ToArray());
        var received = new byte[3];
        await server.GetStream().ReadExactlyAsync(received);

        // Then
        await Assert.That(System.Text.Encoding.ASCII.GetString(received)).IsEqualTo("GET");
    }
}
