namespace Devlead.Rex.Client.Sample.Commands.Forward;

/// <summary>
/// Starts forwards with <see cref="IRexPortForwarder.StartAsync"/> and keeps them up, reconnecting if the server
/// restarts, until Ctrl+C closes them.
/// </summary>
public sealed class StartCommand(IAnsiConsole console, IRexPortForwarder forwarder, ConsoleCancellation cancellation)
    : AsyncCommand<ForwardStartSettings>
{
    public override Task<int> ExecuteAsync(CommandContext context, ForwardStartSettings settings, CancellationToken cancellationToken)
        => cancellation.RunAsync(
            async stopping =>
            {
                await using var run = await forwarder.StartAsync(settings.GetForwards(), settings.GetOptions(), stopping);

                var table = new Table().AddColumns("Forward", "Block", "Listening on", "Took over");
                foreach (var started in run.Forwards)
                {
                    table.AddRow(
                        Markup.Escape(started.Forward.Spec),
                        Markup.Escape(started.BlockId),
                        Markup.Escape(started.Listen.ToString()),
                        started.TookOver ? "yes" : "no");
                }

                console.Write(table);
                console.MarkupLineInterpolated($"Forwarding in session [green]{run.SessionId}[/]. Press Ctrl+C to stop.");

                await ConsoleCancellation.WaitAsync(run.Completion, stopping);
                return 0;
            },
            cancellationToken);
}
