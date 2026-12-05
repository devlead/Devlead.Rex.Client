namespace Devlead.Rex.Client.Api.Protocol;

/// <summary>The answer to <see cref="SessionListClientsRequest"/>, with what this client uses of it.</summary>
public sealed record SessionListClientsResponse(IReadOnlyList<SessionListClientsResponse.ListedClient>? Clients)
{
    public const string Connected = "connected";

    /// <param name="ClientId">The client's ID.</param>
    /// <param name="Info">What the client said about itself in its hello.</param>
    /// <param name="ConnectionState">connected, or lost while the server waits for it to come back.</param>
    public sealed record ListedClient(string ClientId, ClientDetails? Info, string? ConnectionState);

    /// <param name="Name">The program's name, such as rex.</param>
    /// <param name="Label">The client's label; the rex CLI sends the machine's name.</param>
    public sealed record ClientDetails(string? Name, string? Label);
}
