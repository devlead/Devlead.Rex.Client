using Devlead.Rex.Client.Api.Protocol;

namespace Devlead.Rex.Client.Api;

public sealed partial class RexApiRexClient
{
    public Task<int> GetApiRevisionAsync(CancellationToken cancellationToken) => Task.FromResult(api.ServerApiRevision);

    public async Task SendInputAsync(string blockId, IReadOnlyList<RexInput> parts, CancellationToken cancellationToken)
    {
        RexTerminalSupport.CheckInput(parts, api.ServerApiRevision, api.Revision);
        var session = await GetSessionAsync(blockId, cancellationToken);
        await api.CallAsync(TerminalInputRequest.From(session, blockId, parts), cancellationToken);
    }

    public async Task<string> CaptureAsync(string blockId, RexCapture? capture, CancellationToken cancellationToken)
    {
        capture ??= new RexCapture();
        RexTerminalSupport.CheckCapture(capture, api.ServerApiRevision, api.Revision);
        var session = await GetSessionAsync(blockId, cancellationToken);
        var first = await api.CallAsync(TerminalFormatRequest.From(session, blockId, capture), cancellationToken);
        return await RexTerminalSupport.ReadAllAsync(
            first,
            (id, offset, token) => api.CallAsync(
                new TerminalBlobReadRequest(session, blockId, new(id, offset, TerminalFormatRequest.MaxBytes)), token),
            cancellationToken);
    }
}
