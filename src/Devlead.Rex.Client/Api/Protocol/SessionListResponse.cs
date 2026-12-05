namespace Devlead.Rex.Client.Api.Protocol;

/// <summary>The answer to <see cref="SessionListRequest"/>.</summary>
public sealed record SessionListResponse(IReadOnlyList<SessionListResponse.ListedSession>? Sessions)
{
    public sealed record ListedSession(string SessionId, string Label);
}
