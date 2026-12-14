namespace Devlead.Rex.Client.Testing;

/// <summary>
/// An <see cref="IRexClient"/> that calls a <see cref="FakeRexServer"/> directly, for app tests that don't care
/// how the app reaches Rex. It sends the same requests as the API client, so the server records the same calls.
/// </summary>
/// <param name="server">The server it calls.</param>
/// <param name="revision">The API revisions it accepts, as a real client's setting does. Null means <see cref="RexApiRevision.Default"/>.</param>
public sealed class FakeRexClient(FakeRexServer server, RexApiRevision? revision = null) : IRexClient
{
    private readonly RexApiRevision revision = revision ?? RexApiRevision.Default;

    public string Transport => "fake Rex";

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

    public Task<RexSplitResult> SplitAsync(
        string anchorBlock,
        RexSplit split,
        double ratio,
        RexLayout layout,
        bool focus,
        CancellationToken cancellationToken)
    {
        var result = Call(RexLayoutWire.NewSplit(server.SessionId, anchorBlock, split, ratio, layout, focus));
        Call(new DisownBlockRequest(server.SessionId, result.BlockIds));
        return Task.FromResult(RexLayoutWire.ToResult(result));
    }

    public Task ResizeAsync(string beforeBlock, string afterBlock, RexDirection direction, double ratio, CancellationToken cancellationToken)
    {
        Call(new ResizePaneRequest(server.SessionId, direction, beforeBlock, afterBlock, ratio));
        return Task.CompletedTask;
    }

    public Task SetBlockLabelAsync(string blockId, string label, CancellationToken cancellationToken)
    {
        Call(new SetBlockLabelRequest(server.SessionId, blockId, label));
        return Task.CompletedTask;
    }

    public async Task<IReadOnlyList<RexBlock>> GetWindowBlocksAsync(string blockId, CancellationToken cancellationToken)
        => (await GetWindowLayoutAsync(blockId, cancellationToken))?.Blocks ?? [];

    public Task<RexWindowLayout?> GetWindowLayoutAsync(string blockId, CancellationToken cancellationToken)
        => Task.FromResult(RexLayoutWire.FindWindow(Call(new SessionViewRequest(server.SessionId)), blockId));

    public Task FocusBlockAsync(string blockId, CancellationToken cancellationToken)
    {
        Call(new FocusBlockRequest(server.SessionId, blockId));
        return Task.CompletedTask;
    }

    public Task<bool> ZoomBlockAsync(string blockId, bool? zoom, CancellationToken cancellationToken)
        => Task.FromResult(Call(new ZoomBlockRequest(server.SessionId, blockId, zoom)).Zoomed);

    public Task SwapBlocksAsync(string blockId, string otherBlockId, CancellationToken cancellationToken)
    {
        Call(new SwapBlocksRequest(server.SessionId, blockId, otherBlockId));
        return Task.CompletedTask;
    }

    public Task<RexWindowResult> NewWindowAsync(string sessionBlock, string label, RexLayout layout, bool focus, CancellationToken cancellationToken)
    {
        var result = Call(RexLayoutWire.NewWindow(server.SessionId, label, layout, focus));
        Call(new DisownBlockRequest(server.SessionId, result.BlockIds));
        return Task.FromResult(new RexWindowResult(result.WindowId, result.BlockIds));
    }

    public async Task SetWindowLabelAsync(string blockId, string label, CancellationToken cancellationToken)
        => Call(new SetWindowLabelRequest(server.SessionId, await WindowIdAsync(blockId, cancellationToken), label));

    public Task CloseBlockAsync(string blockId, CancellationToken cancellationToken)
    {
        try
        {
            Call(new BlockCloseRequest(server.SessionId, blockId));
        }
        catch (RexApiException ex) when (ex.Status == 404)
        {
            // Already closed, as the real clients allow.
        }

        return Task.CompletedTask;
    }

    public async Task CloseWindowAsync(string blockId, CancellationToken cancellationToken)
    {
        try
        {
            Call(new CloseWindowRequest(server.SessionId, await WindowIdAsync(blockId, cancellationToken)));
        }
        catch (RexApiException ex) when (ex.Status == 404)
        {
            // Already closed, as the real clients allow.
        }
    }

    public Task<RexServerStatus> GetServerStatusAsync(CancellationToken cancellationToken)
        => Task.FromResult(RexServerStatus.From(Call(new ServerStatusRequest()), Call(new ServerVersionRequest()).RexVersion));

    /// <summary>The revision the server's <see cref="FakeRexServer.ApiRevision"/> and the setting agree on.</summary>
    public Task<int> GetApiRevisionAsync(CancellationToken cancellationToken)
        => Task.FromResult(Math.Min(server.ApiRevision, revision.Highest));

    public async Task SendInputAsync(string blockId, IReadOnlyList<RexInput> parts, CancellationToken cancellationToken)
    {
        RexTerminalSupport.CheckInput(parts, await GetApiRevisionAsync(cancellationToken), revision);
        Call(TerminalInputRequest.From(server.SessionId, blockId, parts));
    }

    public async Task<string> CaptureAsync(string blockId, RexCapture? capture, CancellationToken cancellationToken)
    {
        capture ??= new RexCapture();
        RexTerminalSupport.CheckCapture(capture, await GetApiRevisionAsync(cancellationToken), revision);
        return await RexTerminalSupport.ReadAllAsync(
            Call(TerminalFormatRequest.From(server.SessionId, blockId, capture)),
            (id, offset, _) => Task.FromResult(
                Call(new TerminalBlobReadRequest(server.SessionId, blockId, new(id, offset, TerminalFormatRequest.MaxBytes)))),
            cancellationToken);
    }

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    private async Task<string> WindowIdAsync(string blockId, CancellationToken cancellationToken)
        => (await GetWindowLayoutAsync(blockId, cancellationToken))?.WindowId
            ?? throw new RexApiException(SessionViewRequest.MethodName, "not_found", 404, $"No window holds {blockId}.");

    private TResponse Call<TResponse>(IRexRequest<TResponse> request)
    {
        try
        {
            return server.Invoke(request);
        }
        catch (FakeRexException ex)
        {
            throw new RexApiException(request.Method, ex.Code, ex.Status, ex.Message);
        }
    }
}
