namespace Devlead.Rex.Client.Sample.Commands.Status;

/// <summary>
/// Reports program state with <see cref="ProgramStatusReporter"/> (OSC 7501): working with progress, blocked on a
/// question, then done, or an error after Ctrl+C. Rex shows it on the pane and tab.
/// </summary>
public sealed class ReportCommand(IAnsiConsole console, ProgramStatusReporter status, ConsoleCancellation cancellation)
    : AsyncCommand<StatusReportSettings>
{
    public override Task<int> ExecuteAsync(CommandContext context, StatusReportSettings settings, CancellationToken cancellationToken)
        => cancellation.RunAsync(
            async stopping =>
            {
                if (!status.IsEnabled)
                {
                    console.MarkupLine("[yellow]Not in a Rex terminal, so the reports go nowhere. The steps still run.[/]");
                }

                try
                {
                    for (var step = 1; step <= settings.Steps; step++)
                    {
                        var message = string.Create(CultureInfo.InvariantCulture, $"Step {step} of {settings.Steps}");
                        status.Report(ProgramState.Working, message, progress: step * 100 / settings.Steps);
                        console.MarkupLineInterpolated($"[aqua]Working[/] {message}");
                        await Task.Delay(settings.Delay, stopping);
                    }

                    status.Report(ProgramState.Blocked, "Waiting for an answer", kind: BlockedKind.Question, title: "Question");
                    console.MarkupLine("[yellow]Blocked[/] Waiting for an answer");
                    await Task.Delay(settings.Delay * 2, stopping);

                    status.Report(ProgramState.Done, "Finished");
                    console.MarkupLine("[green]Done[/] Finished");
                    return 0;
                }
                catch (OperationCanceledException) when (stopping.IsCancellationRequested)
                {
                    status.Report(ProgramState.Error, "Cancelled");
                    console.MarkupLine("[red]Error[/] Cancelled");
                    return 1;
                }
            },
            cancellationToken);
}
