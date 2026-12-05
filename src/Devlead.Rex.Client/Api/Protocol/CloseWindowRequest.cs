namespace Devlead.Rex.Client.Api.Protocol;

/// <summary>session.close_window: closes a window and every block in it.</summary>
/// <param name="SessionId">The session, or null when rex api call -s names it.</param>
/// <param name="WindowId">The window. A window ID can't stand in for the session in rex api call -s.</param>
public sealed record CloseWindowRequest(string? SessionId, string WindowId) : IRexRequest<RexEmptyResponse>
{
    public const string MethodName = "session.close_window";

    string IRexRequest<RexEmptyResponse>.Method => MethodName;
}
