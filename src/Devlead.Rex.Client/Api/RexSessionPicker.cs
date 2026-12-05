using Devlead.Rex.Client.Api.Protocol;

namespace Devlead.Rex.Client.Api;

/// <summary>
/// Picks the session a copy or a forward keeps its blocks in, as the rex CLI does.
/// </summary>
internal static class RexSessionPicker
{
    /// <summary>
    /// The session named by <paramref name="session"/> (an ID or label); otherwise the session holding
    /// <paramref name="contextBlock"/>, the caller's own pane; otherwise the server's first session. A server without
    /// sessions gets a new one labelled <paramref name="createLabel"/>, which the caller owns and should destroy.
    /// </summary>
    /// <exception cref="ArgumentException">No session has that ID or label.</exception>
    public static async Task<(string SessionId, bool Created)> PickAsync(
        RexApiClient api, string? session, string? contextBlock, string createLabel, CancellationToken cancellationToken)
    {
        if (session is null && contextBlock is not null)
        {
            var resolved = await api.CallAsync(
                new TargetResolveRequest(["session"], [string.Empty], new TargetResolveRequest.ResolveContext(contextBlock)),
                cancellationToken);

            if (resolved.Results is [{ Status: TargetResolveResponse.Resolved, Target.SessionId: { } current }, ..])
            {
                return (current, false);
            }
        }

        var sessions = (await api.CallAsync(new SessionListRequest(), cancellationToken)).Sessions ?? [];

        if (session is not null)
        {
            return sessions.FirstOrDefault(listed => listed.SessionId == session || listed.Label == session) is { } named
                ? (named.SessionId, false)
                : throw new ArgumentException($"The Rex server has no session \"{session}\".", nameof(session));
        }

        return sessions.Count > 0
            ? (sessions[0].SessionId, false)
            : ((await api.CallAsync(new SessionCreateRequest(createLabel), cancellationToken)).SessionId, true);
    }
}
