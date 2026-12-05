using Devlead.Rex.Client.Api.Protocol;

namespace Devlead.Rex.Client.Cli;

public sealed partial class RexCliClient
{
    public async Task<RexWindowResult> NewWindowAsync(string sessionBlock, string label, RexLayout layout, bool focus, CancellationToken cancellationToken)
    {
        var request = RexLayoutWire.NewWindow(null, label, layout, focus);
        var result = await CallApiJsonAsync(sessionBlock, request, cancellationToken);
        return result.BlockIds is []
            ? throw new RexCliException(["api", "call", NewWindowRequest.MethodName], 0, "returned no block id")
            : new RexWindowResult(result.WindowId, result.BlockIds);
    }

    public async Task SetWindowLabelAsync(string blockId, string label, CancellationToken cancellationToken)
        => await CallApiAsync(blockId, new SetWindowLabelRequest(null, await GetWindowIdAsync(blockId, cancellationToken), label), cancellationToken);

    public async Task CloseWindowAsync(string blockId, CancellationToken cancellationToken)
    {
        try
        {
            await CallApiAsync(blockId, new CloseWindowRequest(null, await GetWindowIdAsync(blockId, cancellationToken)), cancellationToken);
        }
        catch (RexCliException ex) when (ex.IsNotFound)
        {
            LogWindowAlreadyClosed(blockId);
        }
        catch (Exception ex) when (ex is RexCliException or IOException or System.ComponentModel.Win32Exception)
        {
            LogCloseWindowFailed(ex, blockId);
        }
    }

    /// <summary>The window that holds <paramref name="blockId"/>, since a window ID can't stand in for the session in -s.</summary>
    private async Task<string> GetWindowIdAsync(string blockId, CancellationToken cancellationToken)
        => (await GetWindowLayoutAsync(blockId, cancellationToken))?.WindowId
            ?? throw new RexCliException(["api", "call", SessionViewRequest.MethodName], 1, $"block \"{blockId}\" not found");

    [LoggerMessage(Level = LogLevel.Debug, Message = "The window that held {BlockId} was already closed.")]
    private partial void LogWindowAlreadyClosed(string blockId);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Failed to close the window that holds {BlockId}")]
    private partial void LogCloseWindowFailed(Exception exception, string blockId);
}
