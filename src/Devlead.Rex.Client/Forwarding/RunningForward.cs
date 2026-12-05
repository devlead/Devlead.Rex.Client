namespace Devlead.Rex.Client.Forwarding;

/// <summary>
/// One forward of a <see cref="RexForwardRun"/>: its block, its local listener for -L, and what stops it.
/// </summary>
internal sealed class RunningForward(RexStartedForward started, LocalListener? listener, CancellationToken runStopping)
    : IDisposable
{
    private readonly CancellationTokenSource stopping = CancellationTokenSource.CreateLinkedTokenSource(runStopping);

    public RexStartedForward Started { get; } = started;

    public string BlockId => Started.BlockId;

    public LocalListener? Listener { get; } = listener;

    /// <summary>Cancelled when the forward stops: its accept loop and connections end with it.</summary>
    public CancellationToken Stopping => stopping.Token;

    /// <summary>The loop that accepts -L connections, once it runs.</summary>
    public Task? AcceptLoop { get; set; }

    public void Stop()
    {
        try
        {
            stopping.Cancel();
        }
        catch (ObjectDisposedException)
        {
        }

        Listener?.Dispose();
    }

    public void Dispose()
    {
        Stop();
        stopping.Dispose();
    }
}
