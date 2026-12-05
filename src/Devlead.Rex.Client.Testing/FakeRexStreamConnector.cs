namespace Devlead.Rex.Client.Testing;

/// <summary>
/// Connects <see cref="RexApiClient"/> and data streams to a <see cref="FakeRexServer"/>, whatever the endpoint.
/// </summary>
public sealed class FakeRexStreamConnector(FakeRexServer server) : IRexStreamConnector
{
    private readonly Lock gate = new();
    private readonly List<string> endpoints = [];

    /// <summary>The endpoint of every connection made, in order.</summary>
    public IReadOnlyList<string> Endpoints
    {
        get
        {
            lock (gate)
            {
                return [.. endpoints];
            }
        }
    }

    /// <summary>
    /// Whether this connector reaches the server. Set false to cut one app off while others sharing the server, through
    /// connectors of their own, still reach it; <see cref="FakeRexServer.Reachable"/> cuts every app off.
    /// </summary>
    public bool Reachable { get; set; } = true;

    public ValueTask<Stream> ConnectAsync(RexEndpoint endpoint, CancellationToken cancellationToken)
    {
        lock (gate)
        {
            endpoints.Add(endpoint.ToString());
        }

        if (!Reachable)
        {
            return ValueTask.FromException<Stream>(new IOException("This connector can't reach the fake Rex server."));
        }

        return ValueTask.FromResult(server.Connect());
    }
}
