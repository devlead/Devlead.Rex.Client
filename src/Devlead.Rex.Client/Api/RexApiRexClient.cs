using Devlead.Rex.Client.Api.Protocol;
using Devlead.Rex.Client.Cli;

namespace Devlead.Rex.Client.Api;

/// <summary>
/// Implements the app's Rex operations with the in-process <see cref="RexApiClient"/>.
/// </summary>
public sealed partial class RexApiRexClient(RexApiClient api, RexCliClient fallback, ILogger<RexApiRexClient> logger) : IRexClient
{
    private string? sessionId;

    public string Transport => $"Rex API ({api.Endpoint.DisplayName})";

    public ValueTask DisposeAsync() => api.DisposeAsync();

    /// <summary>
    /// Finds the session that holds <paramref name="blockId"/> and attaches to it, which session methods require.
    /// </summary>
    private async Task<string> GetSessionAsync(string blockId, CancellationToken cancellationToken)
    {
        if (sessionId is not null)
        {
            return sessionId;
        }

        // With kinds = [session], a block's full ID names the session that holds it.
        var resolved = await api.CallAsync(new TargetResolveRequest(["session"], [blockId]), cancellationToken);

        if (resolved.Results is not [{ Status: TargetResolveResponse.Resolved, Target.SessionId: { } session }, ..])
        {
            throw new RexProtocolException($"Rex couldn't find the session that holds {blockId}.");
        }

        await api.CallAsync(new SessionAttachRequest(session), cancellationToken);
        return sessionId = session;
    }
}
