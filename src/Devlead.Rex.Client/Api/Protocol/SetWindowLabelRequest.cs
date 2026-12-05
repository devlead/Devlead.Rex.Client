namespace Devlead.Rex.Client.Api.Protocol;

/// <summary>session.set_window_label: sets a tab's title.</summary>
/// <param name="SessionId">The session, or null when rex api call -s names it.</param>
/// <param name="WindowId">The window.</param>
/// <param name="Label">The title.</param>
public sealed record SetWindowLabelRequest(string? SessionId, string WindowId, string Label) : IRexRequest<RexEmptyResponse>
{
    public const string MethodName = "session.set_window_label";

    string IRexRequest<RexEmptyResponse>.Method => MethodName;
}
