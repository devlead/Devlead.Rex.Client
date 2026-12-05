namespace Devlead.Rex.Client.Sample.Hosting;

/// <summary>
/// Turns Ctrl+C into cancellation, so commands that run until stopped close their forwards and connections cleanly.
/// </summary>
public sealed class ConsoleCancellation
{
    /// <summary>
    /// Runs <paramref name="action"/> with a token that Ctrl+C or <paramref name="cancellationToken"/> cancels.
    /// </summary>
    public async Task<int> RunAsync(Func<CancellationToken, Task<int>> action, CancellationToken cancellationToken)
    {
        using var stopping = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);

        void OnCancelKeyPress(object? sender, ConsoleCancelEventArgs e)
        {
            e.Cancel = true;
            stopping.Cancel();
        }

        System.Console.CancelKeyPress += OnCancelKeyPress;
        try
        {
            return await action(stopping.Token);
        }
        finally
        {
            System.Console.CancelKeyPress -= OnCancelKeyPress;
        }
    }

    /// <summary>Waits for <paramref name="task"/>, or until <paramref name="cancellationToken"/> is cancelled, without throwing on cancellation.</summary>
    public static async Task WaitAsync(Task task, CancellationToken cancellationToken)
    {
        try
        {
            await task.WaitAsync(cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
        }
    }
}
