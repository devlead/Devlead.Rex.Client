namespace Devlead.Rex.Client.Sample.Commands.Status;

/// <summary>
/// Tells Rex how to start this program again after a restart, with <see cref="ProgramResumeReporter"/> (OSC 7577),
/// and takes it back on Ctrl+C. Rex only trusts reports signed with the token it sets in its terminals.
/// </summary>
public sealed class ResumeCommand(IAnsiConsole console, ProgramResumeReporter resume, ConsoleCancellation cancellation)
    : AsyncCommand<EmptyCommandSettings>
{
    public override Task<int> ExecuteAsync(CommandContext context, EmptyCommandSettings settings, CancellationToken cancellationToken)
        => cancellation.RunAsync(
            async stopping =>
            {
                if (!resume.IsEnabled)
                {
                    console.MarkupLine($"[yellow]{ProgramResumeReporter.TokenVariable} isn't set, which Rex does in its terminals.[/]");
                    return 0;
                }

                var command = RexTerminal.Sample("status", "resume");
                resume.Report(command, Environment.CurrentDirectory);
                console.MarkupLineInterpolated($"Rex will run [green]{string.Join(' ', command)}[/] after a restart. Press Ctrl+C to stop.");

                await ConsoleCancellation.WaitAsync(Task.Delay(Timeout.Infinite, stopping), stopping);
                resume.Clear();
                console.MarkupLine("Took the resume command back.");
                return 0;
            },
            cancellationToken);
}
