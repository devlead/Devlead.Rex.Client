using System.Text.Json.Nodes;
using System.Threading.Channels;

namespace Devlead.Rex.Client.Testing;

public sealed partial class FakeRexServer
{
    private readonly Dictionary<string, Client> clients = [];
    private readonly List<ControlConnection> controlConnections = [];
    private int lastClient;

    /// <summary>The clients whose control connection is up, in the order they connected.</summary>
    public IReadOnlyList<string> ConnectedClients
    {
        get
        {
            lock (gate)
            {
                return [.. controlConnections.Select(connection => connection.Client.Id)];
            }
        }
    }

    /// <summary>
    /// Drops every control connection, as a network failure would. Their clients stay, as lost, so a reconnect with the
    /// reconnect token resumes them, until <see cref="ForgetLostClients"/>.
    /// </summary>
    public void DropConnections()
    {
        lock (gate)
        {
            foreach (var connection in controlConnections)
            {
                connection.Dropping.Cancel();
            }
        }
    }

    /// <summary>
    /// Forgets the clients whose connection is lost, as the server does once they've been away too long: their tokens no
    /// longer resume them, and the forwards they owned show as orphaned.
    /// </summary>
    public void ForgetLostClients()
    {
        lock (gate)
        {
            foreach (var client in clients.Values.Where(client => client.Connection is null).ToList())
            {
                clients.Remove(client.Id);
            }
        }
    }

    /// <summary>A hello: resumes the lost client its reconnect token names, or makes a new one.</summary>
    private (ControlConnection Connection, bool Resumed) Hello(RexFrame.Hello hello)
    {
        lock (gate)
        {
            var client = hello.ReconnectToken is { } token
                ? clients.Values.FirstOrDefault(lost => lost.Connection is null && lost.ReconnectToken == token)
                : null;
            var resumed = client is not null;

            if (client is null)
            {
                client = new Client(NewId("client", ++lastClient), hello.Client.Name, hello.Client.Label);
                clients[client.Id] = client;
            }

            client.ReconnectToken = string.Create(CultureInfo.InvariantCulture, $"token-{client.Id}-{++client.Tokens}");
            var connection = new ControlConnection(client, CancellationTokenSource.CreateLinkedTokenSource(stopping.Token));
            client.Connection = connection;
            controlConnections.Add(connection);
            return (connection, resumed);
        }
    }

    private void Disconnect(ControlConnection connection)
    {
        lock (gate)
        {
            controlConnections.Remove(connection);
            if (connection.Client.Connection == connection)
            {
                connection.Client.Connection = null;
            }
        }
    }

    private JsonElement? ListClients(SessionListClientsRequest request)
    {
        CheckSession(request.SessionId);
        return Write(
            new SessionListClientsResponse(
            [
                .. clients.Values
                    .Where(client => client.Sessions.Contains(request.SessionId))
                    .Select(client => new SessionListClientsResponse.ListedClient(
                        client.Id,
                        new(client.Name, client.Label),
                        client.Connection is null ? "lost" : SessionListClientsResponse.Connected)),
            ]),
            RexJsonContext.Default.SessionListClientsResponse);
    }

    /// <summary>Sends a session event to every connected client attached to the session. Call under the gate.</summary>
    private void PushSessionEvent(string sessionId, string type, JsonNode payload)
    {
        foreach (var connection in controlConnections.Where(connection => connection.Client.Sessions.Contains(sessionId)))
        {
            var message = new JsonObject
            {
                ["type"] = "event",
                ["seq"] = ++connection.Seq,
                ["payload"] = new JsonObject
                {
                    ["type"] = "session_event",
                    ["payload"] = new JsonObject
                    {
                        ["session_id"] = sessionId,
                        ["event"] = new JsonObject { ["type"] = type, ["payload"] = payload.DeepClone() },
                    },
                },
            };
            connection.Outbox.Writer.TryWrite(Encoding.UTF8.GetBytes(message.ToJsonString()));
        }
    }

    /// <summary>A client of the server, which outlives its control connection until it's forgotten.</summary>
    private sealed class Client(string id, string name, string? label)
    {
        public string Id { get; } = id;

        public string Name { get; } = name;

        public string? Label { get; } = label;

        public string? ReconnectToken { get; set; }

        public int Tokens { get; set; }

        /// <summary>Its connection, or null while it's lost.</summary>
        public ControlConnection? Connection { get; set; }

        /// <summary>The sessions it attached to, which a resumed connection keeps.</summary>
        public HashSet<string> Sessions { get; } = [];
    }

    /// <summary>One control connection: what it sends, in order, and what drops it.</summary>
    private sealed class ControlConnection(Client client, CancellationTokenSource dropping)
    {
        public Client Client { get; } = client;

        public Channel<byte[]> Outbox { get; } = Channel.CreateUnbounded<byte[]>(new UnboundedChannelOptions { SingleReader = true });

        public CancellationTokenSource Dropping { get; } = dropping;

        public long Seq { get; set; }
    }
}
