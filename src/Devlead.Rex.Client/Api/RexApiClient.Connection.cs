namespace Devlead.Rex.Client.Api;

public sealed partial class RexApiClient
{
    private const int MaxResponseHeadLength = 8192;

    /// <summary>
    /// Asks the server to switch the stream to the WebSocket protocol at <paramref name="path"/>, as HTTP/1.1 does.
    /// </summary>
    internal static async Task UpgradeAsync(
        Stream stream, RexEndpoint endpoint, string path, string subprotocol, CancellationToken cancellationToken)
    {
        var key = Convert.ToBase64String(Guid.NewGuid().ToByteArray());
        var request =
            $"GET {path} HTTP/1.1\r\n" +
            $"Host: {endpoint.HostHeader}\r\n" +
            "Upgrade: websocket\r\n" +
            "Connection: Upgrade\r\n" +
            $"Sec-WebSocket-Key: {key}\r\n" +
            "Sec-WebSocket-Version: 13\r\n" +
            $"Sec-WebSocket-Protocol: {subprotocol}\r\n" +
            "\r\n";

        await stream.WriteAsync(Encoding.ASCII.GetBytes(request), cancellationToken);
        await stream.FlushAsync(cancellationToken);

        var response = await ReadHeadAsync(stream, cancellationToken)
            ?? throw new RexProtocolException("The Rex server closed the connection during the upgrade.");

        if (!response.StartsWith("HTTP/1.1 101", StringComparison.Ordinal))
        {
            throw new RexProtocolException($"The Rex server refused the upgrade: {response.Split("\r\n")[0]}");
        }
    }

    /// <summary>
    /// Reads an HTTP head up to and including its blank line, one byte at a time, so no WebSocket bytes are consumed.
    /// </summary>
    /// <returns>The head, or null when the stream ended first or the head is too long.</returns>
    internal static async Task<string?> ReadHeadAsync(Stream stream, CancellationToken cancellationToken)
    {
        var head = new StringBuilder();
        var one = new byte[1];

        while (!head.ToString().EndsWith("\r\n\r\n", StringComparison.Ordinal))
        {
            if (head.Length > MaxResponseHeadLength || await stream.ReadAsync(one, cancellationToken) == 0)
            {
                return null;
            }

            head.Append((char)one[0]);
        }

        return head.ToString();
    }
}
