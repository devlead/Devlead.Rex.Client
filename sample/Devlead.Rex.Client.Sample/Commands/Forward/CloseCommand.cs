namespace Devlead.Rex.Client.Sample.Commands.Forward;

/// <summary>
/// Closes forwards with <see cref="IRexPortForwarder.CloseAsync"/>, <see cref="IRexPortForwarder.CloseOrphanedAsync"/>
/// or <see cref="IRexPortForwarder.CloseAllAsync"/>.
/// </summary>
public sealed class CloseCommand(IAnsiConsole console, IRexPortForwarder forwarder) : AsyncCommand<ForwardCloseSettings>
{
    public override async Task<int> ExecuteAsync(CommandContext context, ForwardCloseSettings settings, CancellationToken cancellationToken)
    {
        var closed = settings switch
        {
            { All: true } => await forwarder.CloseAllAsync(settings.GetOptions(), cancellationToken),
            { Orphaned: true } => await forwarder.CloseOrphanedAsync(settings.GetOptions(), cancellationToken),
            _ => await forwarder.CloseAsync(settings.Ids, settings.GetOptions(), cancellationToken),
        };

        console.MarkupLineInterpolated($"Closed {closed.Count} forward(s).");
        foreach (var id in closed)
        {
            console.MarkupLineInterpolated($"  [grey]{id}[/]");
        }

        return 0;
    }
}
