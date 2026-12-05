namespace Devlead.Rex.Client.Api.Protocol;

/// <summary>session.new_window: opens a window (a tab) with a layout of blocks.</summary>
/// <param name="SessionId">The session, or null when rex api call -s names it.</param>
/// <param name="WindowLabel">The tab's title.</param>
/// <param name="Focus">Whether the new window becomes the active one.</param>
/// <param name="Layout">The block, or tree of splits and blocks, to open.</param>
/// <param name="IdempotencyKey">Makes a retried call open the window once.</param>
/// <remarks>A new window keeps the ratios in <paramref name="Layout"/>.</remarks>
public sealed record NewWindowRequest(
    string? SessionId,
    string WindowLabel,
    bool Focus,
    LayoutNode Layout,
    string? IdempotencyKey = null) : IRexRequest<NewWindowResponse>
{
    public const string MethodName = "session.new_window";

    string IRexRequest<NewWindowResponse>.Method => MethodName;
}
