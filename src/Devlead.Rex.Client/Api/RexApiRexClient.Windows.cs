using Devlead.Rex.Client.Api.Protocol;

namespace Devlead.Rex.Client.Api;

public sealed partial class RexApiRexClient
{
    public async Task<RexWindowResult> NewWindowAsync(string sessionBlock, string label, RexLayout layout, bool focus, CancellationToken cancellationToken)
    {
        var request = RexLayoutWire.NewWindow(null, label, layout, focus);
        var session = await GetSessionAsync(sessionBlock, cancellationToken);
        var result = await api.CallAsync(request with { SessionId = session }, cancellationToken);

        if (result.BlockIds is [])
        {
            throw new RexProtocolException($"{NewWindowRequest.MethodName} returned no block id.");
        }

        await DisownAsync(session, result.BlockIds, cancellationToken);
        return new RexWindowResult(result.WindowId, result.BlockIds);
    }

    public async Task SetWindowLabelAsync(string blockId, string label, CancellationToken cancellationToken)
    {
        var (session, windowId) = await GetWindowAsync(blockId, cancellationToken);
        await api.CallAsync(new SetWindowLabelRequest(session, windowId, label), cancellationToken);
    }

    public async Task CloseWindowAsync(string blockId, CancellationToken cancellationToken)
    {
        try
        {
            var (session, windowId) = await GetWindowAsync(blockId, cancellationToken);
            await api.CallAsync(new CloseWindowRequest(session, windowId), cancellationToken);
        }
        catch (RexApiException ex) when (ex.Status == 404)
        {
            LogWindowAlreadyClosed(blockId);
        }
        catch (Exception ex) when (ex is RexApiException or RexProtocolException)
        {
            LogCloseWindowFailed(ex, blockId);
        }
    }

    /// <summary>The window that holds <paramref name="blockId"/>, since a window ID can't name its session.</summary>
    /// <exception cref="RexApiException">No window holds the block, with status 404.</exception>
    private async Task<(string Session, string WindowId)> GetWindowAsync(string blockId, CancellationToken cancellationToken)
    {
        var session = await GetSessionAsync(blockId, cancellationToken);
        var view = await api.CallAsync(new SessionViewRequest(session), cancellationToken);
        return RexLayoutWire.FindWindow(view, blockId) is { } window
            ? (session, window.WindowId)
            : throw new RexApiException(SessionViewRequest.MethodName, "not_found", 404, $"No window holds {blockId}.");
    }

    [LoggerMessage(Level = LogLevel.Debug, Message = "The window that held {BlockId} was already closed.")]
    private partial void LogWindowAlreadyClosed(string blockId);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Failed to close the window that holds {BlockId}")]
    private partial void LogCloseWindowFailed(Exception exception, string blockId);
}
