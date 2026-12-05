namespace Devlead.Rex.Client.Api.Protocol;

/// <summary>session.view: the session's windows, layers, layout trees and blocks.</summary>
/// <param name="SessionId">The session, or null when rex api call -s names it.</param>
public sealed record SessionViewRequest(string? SessionId) : IRexRequest<SessionViewResponse>
{
    public const string MethodName = "session.view";

    string IRexRequest<SessionViewResponse>.Method => MethodName;
}
