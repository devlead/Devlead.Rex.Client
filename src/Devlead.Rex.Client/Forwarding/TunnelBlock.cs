using Devlead.Rex.Client.Api;
using Devlead.Rex.Client.Api.Protocol;

namespace Devlead.Rex.Client.Forwarding;

/// <summary>
/// A tunnel block in a session, with its info and the client that owns it or owned it last.
/// </summary>
/// <remarks>
/// Captured from rex forward ls: session.list_blocks, session.list_clients, and the info of each tunnel. The state comes
/// from the last owner in the client list: connected is active, lost is away, and a client that's no longer listed is
/// orphaned.
/// </remarks>
internal sealed record TunnelBlock(
    string SessionId,
    SessionListBlocksResponse.SessionBlock Block,
    TunnelInfoResponse Info,
    SessionListClientsResponse.ListedClient? Owner)
{
    public RexForwardState State => Owner switch
    {
        { ConnectionState: SessionListClientsResponse.Connected } => RexForwardState.Active,
        not null => RexForwardState.Away,
        null => RexForwardState.Orphaned,
    };

    /// <summary>
    /// Whether this machine left the block behind: its last owner had this machine's label and isn't connected. That's
    /// the block rex forward new takes over when the same forward runs again.
    /// </summary>
    public bool LeftBehindBy(string machine)
        => Owner is { ConnectionState: not SessionListClientsResponse.Connected, Info.Label: { } label }
            && string.Equals(label, machine, StringComparison.OrdinalIgnoreCase);

    public RexForwardInfo ToInfo()
    {
        var local = Info.Flavor == TunnelInfoResponse.Dial;
        return new RexForwardInfo(
            SessionId,
            Block.BlockId,
            State,
            local ? RexForwardDirection.Local : RexForwardDirection.Remote,
            Info.LastOwner ?? Block.Owner,
            Owner?.Info?.Label,
            (local ? Info.ClientAddress : Info.Address) ?? string.Empty,
            (local ? Info.Target : Info.ClientTarget) ?? string.Empty,
            Info.SshAgent is true,
            Info.Connections);
    }

    /// <summary>The tunnel blocks in a session, which the client must be attached to.</summary>
    public static async Task<IReadOnlyList<TunnelBlock>> ListAsync(
        RexApiClient api, string sessionId, CancellationToken cancellationToken)
    {
        var blocks = (await api.CallAsync(new SessionListBlocksRequest(sessionId), cancellationToken)).Blocks ?? [];
        var tunnels = blocks.Where(IsTunnel).ToList();
        if (tunnels.Count == 0)
        {
            return [];
        }

        var clients = (await api.CallAsync(new SessionListClientsRequest(sessionId), cancellationToken)).Clients ?? [];
        var result = new List<TunnelBlock>(tunnels.Count);
        foreach (var block in tunnels)
        {
            TunnelInfoResponse info;
            try
            {
                info = await api.CallAsync(new TunnelInfoRequest(sessionId, block.BlockId), cancellationToken);
            }
            catch (RexApiException)
            {
                // Closed between the list and the info.
                continue;
            }

            var owner = info.LastOwner ?? block.Owner;
            result.Add(new TunnelBlock(sessionId, block, info, clients.FirstOrDefault(client => client.ClientId == owner)));
        }

        return result;
    }

    private static bool IsTunnel(SessionListBlocksResponse.SessionBlock block)
        => block.CreatorName == TunnelDialOptions.Creator
            || block.Flavor is TunnelDialOptions.Flavor or TunnelListenOptions.Flavor;
}
