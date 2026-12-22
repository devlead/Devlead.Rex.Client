using Devlead.Rex.Client.Api.Protocol;

namespace Devlead.Rex.Client.Api;

public sealed partial class RexApiRexClient
{
    public async Task SetBlockLabelAsync(string blockId, string label, CancellationToken cancellationToken)
        => await api.CallAsync(
            new SetBlockLabelRequest(await GetSessionAsync(blockId, cancellationToken), blockId, label),
            cancellationToken);

    public async Task<string> NewBlockAsync(
        string anchorBlock,
        RexSplit split,
        double ratio,
        RexLayout block,
        string? host,
        bool focus,
        CancellationToken cancellationToken)
    {
        if (!string.IsNullOrEmpty(host))
        {
            RexUnsupportedException.ThrowIfUnsupported(RexApiFeature.RemoteBlocks, api.ServerApiRevision, api.Revision);
        }

        var move = RexLayoutWire.MoveBeside(null, string.Empty, anchorBlock, split, ratio);
        var session = await GetSessionAsync(anchorBlock, cancellationToken);
        var hostId = string.IsNullOrEmpty(host)
            ? null
            : RexLayoutWire.HostId(host, await api.CallAsync(new HostsListRequest(), cancellationToken));

        var created = await api.CallAsync(RexLayoutWire.NewBlock(session, block, hostId), cancellationToken);
        var blockId = created.BlockId ?? throw new RexProtocolException($"{SessionNewBlockRequest.MethodName} returned no block id.");

        try
        {
            await api.CallAsync(move with { SessionId = session, BlockId = blockId }, cancellationToken);
            if (focus)
            {
                await api.CallAsync(new FocusBlockRequest(session, blockId), cancellationToken);
            }
        }
        catch
        {
            // A detached block nobody can see would keep running; close it.
            await CloseBlockAsync(blockId, CancellationToken.None);
            throw;
        }

        await DisownAsync(session, [blockId], cancellationToken);
        return blockId;
    }

    public async Task<RexOpenResult> OpenItemsAsync(
        string openerBlock,
        IReadOnlyList<string> paths,
        RexOpenOptions? options,
        CancellationToken cancellationToken)
    {
        var request = OpenItemsRequest.From(null, openerBlock, paths, options);
        RexUnsupportedException.ThrowIfUnsupported(RexApiFeature.OpenItems, api.ServerApiRevision, api.Revision);
        var session = await GetSessionAsync(openerBlock, cancellationToken);
        var opened = await api.CallAsync(request with { SessionId = session }, cancellationToken);
        var blockId = opened.BlockId ?? throw new RexProtocolException($"{OpenItemsRequest.MethodName} returned no block id.");

        // As with a split, the Rex app sizes the block only once nobody owns it.
        await DisownAsync(session, [blockId], cancellationToken);
        return new(blockId, opened.Flavor, opened.Mime);
    }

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
