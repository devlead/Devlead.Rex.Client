using Devlead.Rex.Client.Api;
using Devlead.Rex.Client.Api.Protocol;

namespace Devlead.Rex.Client.Cli;

public sealed partial class RexCliClient
{
    public async Task SetBlockLabelAsync(string blockId, string label, CancellationToken cancellationToken)
        => await CallApiAsync(blockId, new SetBlockLabelRequest(null, blockId, label), cancellationToken);

    /// <remarks>rex has no command for it, so it goes through rex api call, which waits for the block.</remarks>
    public async Task<RexOpenResult> OpenItemsAsync(
        string openerBlock,
        IReadOnlyList<string> paths,
        RexOpenOptions? options,
        CancellationToken cancellationToken)
    {
        var request = OpenItemsRequest.From(null, openerBlock, paths, options);
        RexUnsupportedException.ThrowIfUnsupported(RexApiFeature.OpenItems, await GetApiRevisionAsync(cancellationToken));
        var opened = await CallApiJsonAsync(openerBlock, request, cancellationToken);
        return opened.BlockId is { } blockId
            ? new(blockId, opened.Flavor, opened.Mime)
            : throw new RexCliException(["api", "call", OpenItemsRequest.MethodName], 0, "returned no block id");
    }

    /// <remarks>
    /// Without a host it opens the block as a one-block layout, as <see cref="SplitAsync(string, RexSplit, double, RexLayout, bool, CancellationToken)"/>
    /// does. With one it runs rex block new --host, which prints the new block's ID.
    /// </remarks>
    public async Task<string> NewBlockAsync(
        string anchorBlock,
        RexSplit split,
        double ratio,
        RexLayout block,
        string? host,
        bool focus,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrEmpty(host))
        {
            _ = RexLayoutWire.NewBlock(string.Empty, block, null);
            return (await SplitAsync(anchorBlock, split, ratio, block, focus, cancellationToken)).BlockIds[0];
        }

        RexUnsupportedException.ThrowIfUnsupported(RexApiFeature.RemoteBlocks, await GetApiRevisionAsync(cancellationToken));
        _ = RexLayoutWire.MoveBeside(null, string.Empty, anchorBlock, split, ratio);
        var request = RexLayoutWire.NewBlock(string.Empty, block, null);
        string[] args =
        [
            "block", "new",
            "-b", anchorBlock,
            $"--split={split.ToString().ToLowerInvariant()}",
            "--ratio", ((int)Math.Round(ratio * 100)).ToString(CultureInfo.InvariantCulture),
            "--label", request.Label ?? string.Empty,
            $"--focus={(focus ? "true" : "false")}",
            "--host", host,
            request.Flavor,
            .. request.Options is { } options ? [options.GetRawText()] : Array.Empty<string>(),
        ];

        var output = (await runner.RunAsync(args, cancellationToken)).Trim();
        return output.Length > 0 && !output.Contains('\n', StringComparison.Ordinal)
            ? output
            : throw new RexCliException(args, 0, $"printed no block id: {output}");
    }

    public async Task<IReadOnlyList<RexBlock>> GetWindowBlocksAsync(string blockId, CancellationToken cancellationToken)
    {
        var result = await RunJsonAsync(["block", "ls", "-s", blockId, "--json"], RexJsonContext.Default.BlockListResponse, cancellationToken);

        var windowId = result.Blocks.FirstOrDefault(block => block.BlockId == blockId)?.WindowId;
        return windowId is null
            ? []
            : [.. result.Blocks
                .Where(block => block.WindowId == windowId)
                .Select(block => new RexBlock(block.BlockId, block.Label ?? string.Empty, block.Flavor, block.Host))];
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
