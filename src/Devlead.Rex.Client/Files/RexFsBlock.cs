using Devlead.Rex.Client.Api;
using Devlead.Rex.Client.Api.Protocol;

namespace Devlead.Rex.Client.Files;

/// <summary>
/// An fs block for one copy: created detached in a session of the server, and closed when the copy is done.
/// </summary>
internal sealed class RexFsBlock : IAsyncDisposable
{
    public const string Label = "rex cp";

    private static readonly TimeSpan CloseTimeout = TimeSpan.FromSeconds(5);

    private readonly RexApiClient api;
    private readonly bool ownsSession;

    private RexFsBlock(RexApiClient api, string sessionId, string blockId, bool ownsSession)
    {
        this.api = api;
        this.ownsSession = ownsSession;
        SessionId = sessionId;
        BlockId = blockId;
    }

    public string SessionId { get; }

    public string BlockId { get; }

    /// <summary>
    /// Creates the block in <paramref name="session"/>, or in the server's first session. A server without sessions gets
    /// one for the copy, which goes again with the block.
    /// </summary>
    /// <exception cref="ArgumentException">No session has that ID or label.</exception>
    public static async Task<RexFsBlock> OpenAsync(RexApiClient api, string? session, CancellationToken cancellationToken)
    {
        var (sessionId, ownsSession) = await RexSessionPicker.PickAsync(api, session, contextBlock: null, Label, cancellationToken);

        try
        {
            // Attaching makes this client the block's owner, which its data streams need.
            await api.CallAsync(new SessionAttachRequest(sessionId), cancellationToken);
            var options = JsonSerializer.SerializeToElement(new FsBlockOptions("~"), RexJsonContext.Default.FsBlockOptions);
            var created = await api.CallAsync(
                new SessionNewBlockRequest(sessionId, FsBlockOptions.Flavor, Label, options), cancellationToken);

            return new RexFsBlock(
                api,
                sessionId,
                created.BlockId ?? throw new RexProtocolException("The Rex server created the fs block without an ID."),
                ownsSession);
        }
        catch
        {
            if (ownsSession)
            {
                await QuietlyAsync(api.CallAsync(new SessionDestroyRequest(sessionId), CancellationToken.None));
            }

            throw;
        }
    }

    public async ValueTask DisposeAsync()
    {
        // The copy is over either way, so closing doesn't follow its cancellation, but doesn't wait long either.
        using var timeout = new CancellationTokenSource(CloseTimeout);
        await QuietlyAsync(api.CallAsync(new BlockCloseRequest(SessionId, BlockId), timeout.Token));

        if (ownsSession)
        {
            await QuietlyAsync(api.CallAsync(new SessionDestroyRequest(SessionId), timeout.Token));
        }
    }

    private static async Task QuietlyAsync(Task call)
    {
        try
        {
            await call;
        }
        catch (Exception ex) when (ex is RexApiException or RexProtocolException or OperationCanceledException)
        {
            // Rex closes a block whose owner left, so a close that fails leaves nothing behind for long.
        }
    }
}
