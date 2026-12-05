namespace Devlead.Rex.Client.Api.Protocol;

/// <summary>session.zoom_block: makes a block fill its window, or puts it back.</summary>
/// <param name="SessionId">The session, or null when rex api call -s names it.</param>
/// <param name="BlockId">The block.</param>
/// <param name="Zoom">true zooms, false unzooms, null toggles.</param>
public sealed record ZoomBlockRequest(string? SessionId, string BlockId, bool? Zoom) : IRexRequest<ZoomBlockResponse>
{
    public const string MethodName = "session.zoom_block";

    string IRexRequest<ZoomBlockResponse>.Method => MethodName;
}
