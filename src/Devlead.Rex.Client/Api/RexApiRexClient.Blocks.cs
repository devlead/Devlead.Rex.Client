using Devlead.Rex.Client.Api.Protocol;

namespace Devlead.Rex.Client.Api;

public sealed partial class RexApiRexClient
{
    public async Task SetBlockLabelAsync(string blockId, string label, CancellationToken cancellationToken)
        => await api.CallAsync(
            new SetBlockLabelRequest(await GetSessionAsync(blockId, cancellationToken), blockId, label),
            cancellationToken);

    public async Task<IReadOnlyList<RexBlock>> GetWindowBlocksAsync(string blockId, CancellationToken cancellationToken)
        => (await GetWindowLayoutAsync(blockId, cancellationToken))?.Blocks ?? [];

    public async Task CloseBlockAsync(string blockId, CancellationToken cancellationToken)
    {
        try
        {
            await api.CallAsync(new BlockCloseRequest(await GetSessionAsync(blockId, cancellationToken), blockId), cancellationToken);
        }
        catch (RexApiException ex) when (ex.Status == 404)
        {
            // The pane's process already exited and took the block with it.
            LogAlreadyClosed(blockId);
        }
        catch (RexApiException ex)
        {
            LogCloseFailed(ex, blockId);
        }
        catch (RexProtocolException ex)
        {
            // The connection is gone, so make sure the pane still closes.
            LogClosingWithCli(ex, blockId);
            await fallback.CloseBlockAsync(blockId, cancellationToken);
        }
    }

    [LoggerMessage(Level = LogLevel.Debug, Message = "Block {BlockId} was already closed.")]
    private partial void LogAlreadyClosed(string blockId);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Failed to close block {BlockId}")]
    private partial void LogCloseFailed(Exception exception, string blockId);

    [LoggerMessage(Level = LogLevel.Debug, Message = "Rex API unavailable, closing {BlockId} with the CLI.")]
    private partial void LogClosingWithCli(Exception exception, string blockId);
}
