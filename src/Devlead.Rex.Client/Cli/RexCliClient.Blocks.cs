using Devlead.Rex.Client.Api.Protocol;

namespace Devlead.Rex.Client.Cli;

public sealed partial class RexCliClient
{
    public async Task SetBlockLabelAsync(string blockId, string label, CancellationToken cancellationToken)
        => await CallApiAsync(blockId, new SetBlockLabelRequest(null, blockId, label), cancellationToken);

    public async Task<IReadOnlyList<RexBlock>> GetWindowBlocksAsync(string blockId, CancellationToken cancellationToken)
    {
        var result = await RunJsonAsync(["block", "ls", "-s", blockId, "--json"], RexJsonContext.Default.BlockListResponse, cancellationToken);

        var windowId = result.Blocks.FirstOrDefault(block => block.BlockId == blockId)?.WindowId;
        return windowId is null
            ? []
            : [.. result.Blocks
                .Where(block => block.WindowId == windowId)
                .Select(block => new RexBlock(block.BlockId, block.Label ?? string.Empty))];
    }

    public async Task CloseBlockAsync(string blockId, CancellationToken cancellationToken)
    {
        try
        {
            await runner.RunAsync(["block", "close", blockId], cancellationToken);
        }
        catch (RexCliException ex) when (ex.IsNotFound)
        {
            // The pane's process already exited and took the block with it.
            LogAlreadyClosed(blockId);
        }
        catch (Exception ex) when (ex is RexCliException or IOException or System.ComponentModel.Win32Exception)
        {
            LogCloseFailed(ex, blockId);
        }
    }

    [LoggerMessage(Level = LogLevel.Debug, Message = "Block {BlockId} was already closed.")]
    private partial void LogAlreadyClosed(string blockId);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Failed to close block {BlockId}")]
    private partial void LogCloseFailed(Exception exception, string blockId);
}
