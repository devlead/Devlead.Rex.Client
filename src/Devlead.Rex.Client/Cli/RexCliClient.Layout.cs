using Devlead.Rex.Client.Api.Protocol;

namespace Devlead.Rex.Client.Cli;

public sealed partial class RexCliClient
{
    public async Task<string> SplitAsync(
        string anchorBlock,
        RexSplit split,
        int ratioPercent,
        string label,
        bool focus,
        string workingDirectory,
        IReadOnlyList<string> command,
        CancellationToken cancellationToken)
    {
        string[] args =
        [
            "split",
            "-b", anchorBlock,
            $"--split={split.ToString().ToLowerInvariant()}",
            "--ratio", ratioPercent.ToString(CultureInfo.InvariantCulture),
            "--label", label,
            $"--focus={(focus ? "true" : "false")}",
            "--shell=none",
            "-c", workingDirectory,
            "--json",
            "--",
            .. command,
        ];

        var result = await RunJsonAsync(args, RexJsonContext.Default.NewSplitResponse, cancellationToken);
        return result.BlockIds is [var blockId, ..]
            ? blockId
            : throw new RexCliException(args, 0, "returned no block id");
    }

    /// <remarks>
    /// rex split opens one terminal, so a layout goes through rex api call. The blocks lose their owner when rex exits,
    /// so the Rex app sizes them without a disown.
    /// </remarks>
    public async Task<RexSplitResult> SplitAsync(
        string anchorBlock,
        RexSplit split,
        double ratio,
        RexLayout layout,
        bool focus,
        CancellationToken cancellationToken)
    {
        var request = RexLayoutWire.NewSplit(null, anchorBlock, split, ratio, layout, focus);
        var result = await CallApiJsonAsync(anchorBlock, request, cancellationToken);
        return result.BlockIds is []
            ? throw new RexCliException(["api", "call", NewSplitRequest.MethodName], 0, "returned no block id")
            : RexLayoutWire.ToResult(result);
    }

    public async Task ResizeAsync(string beforeBlock, string afterBlock, RexDirection direction, double ratio, CancellationToken cancellationToken)
        => await CallApiAsync(beforeBlock, new ResizePaneRequest(null, direction, beforeBlock, afterBlock, ratio), cancellationToken);

    public async Task<RexWindowLayout?> GetWindowLayoutAsync(string blockId, CancellationToken cancellationToken)
    {
        try
        {
            return RexLayoutWire.FindWindow(await CallApiJsonAsync(blockId, new SessionViewRequest(null), cancellationToken), blockId);
        }
        catch (RexCliException ex) when (ex.IsNotFound)
        {
            // -s names the session by the block, so a closed block can't name it any more.
            return null;
        }
    }

    public async Task FocusBlockAsync(string blockId, CancellationToken cancellationToken)
        => await CallApiAsync(blockId, new FocusBlockRequest(null, blockId), cancellationToken);

    public async Task<bool> ZoomBlockAsync(string blockId, bool? zoom, CancellationToken cancellationToken)
        => (await CallApiJsonAsync(blockId, new ZoomBlockRequest(null, blockId, zoom), cancellationToken)).Zoomed;

    public async Task SwapBlocksAsync(string blockId, string otherBlockId, CancellationToken cancellationToken)
        => await CallApiAsync(blockId, new SwapBlocksRequest(null, blockId, otherBlockId), cancellationToken);
}
