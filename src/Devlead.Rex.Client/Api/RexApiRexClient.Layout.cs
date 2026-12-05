using Devlead.Rex.Client.Api.Protocol;

namespace Devlead.Rex.Client.Api;

public sealed partial class RexApiRexClient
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
        var result = await SplitAsync(
            anchorBlock, split, ratioPercent / 100.0, new RexLayout.Terminal(label, command, workingDirectory), focus, cancellationToken);
        return result.BlockIds[0];
    }

    public async Task<RexSplitResult> SplitAsync(
        string anchorBlock,
        RexSplit split,
        double ratio,
        RexLayout layout,
        bool focus,
        CancellationToken cancellationToken)
    {
        var request = RexLayoutWire.NewSplit(null, anchorBlock, split, ratio, layout, focus);
        var session = await GetSessionAsync(anchorBlock, cancellationToken);
        var result = await api.CallAsync(request with { SessionId = session }, cancellationToken);

        if (result.BlockIds is [])
        {
            throw new RexProtocolException($"{NewSplitRequest.MethodName} returned no block id.");
        }

        await DisownAsync(session, result.BlockIds, cancellationToken);
        return RexLayoutWire.ToResult(result);
    }

    public async Task ResizeAsync(string beforeBlock, string afterBlock, RexDirection direction, double ratio, CancellationToken cancellationToken)
        => await api.CallAsync(
            new ResizePaneRequest(await GetSessionAsync(beforeBlock, cancellationToken), direction, beforeBlock, afterBlock, ratio),
            cancellationToken);

    public async Task<RexWindowLayout?> GetWindowLayoutAsync(string blockId, CancellationToken cancellationToken)
    {
        var view = await api.CallAsync(new SessionViewRequest(await GetSessionAsync(blockId, cancellationToken)), cancellationToken);
        return RexLayoutWire.FindWindow(view, blockId);
    }

    public async Task FocusBlockAsync(string blockId, CancellationToken cancellationToken)
        => await api.CallAsync(new FocusBlockRequest(await GetSessionAsync(blockId, cancellationToken), blockId), cancellationToken);

    public async Task<bool> ZoomBlockAsync(string blockId, bool? zoom, CancellationToken cancellationToken)
    {
        var result = await api.CallAsync(new ZoomBlockRequest(await GetSessionAsync(blockId, cancellationToken), blockId, zoom), cancellationToken);
        return result.Zoomed;
    }

    public async Task SwapBlocksAsync(string blockId, string otherBlockId, CancellationToken cancellationToken)
        => await api.CallAsync(
            new SwapBlocksRequest(await GetSessionAsync(blockId, cancellationToken), blockId, otherBlockId),
            cancellationToken);

    /// <summary>
    /// Creating blocks makes this connection their owner, and the owner sets a terminal's size. This client never asks
    /// for one, so the panes would stay at 80x24. Give them up, so the Rex app showing them sizes them instead.
    /// </summary>
    private async Task DisownAsync(string session, IReadOnlyList<string> blockIds, CancellationToken cancellationToken)
        => await api.CallAsync(new DisownBlockRequest(session, blockIds), cancellationToken);
}
