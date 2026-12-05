namespace Devlead.Rex.Client.Sample.Commands.Layout;

/// <summary>
/// Reads back the layout of the tab this pane is in, with <see cref="IRexClient.GetWindowLayoutAsync"/>.
/// </summary>
public sealed class ShowCommand(IAnsiConsole console, RexEnvironment environment, IRexClientFactory clients)
    : AsyncCommand<RexSettings>
{
    public override async Task<int> ExecuteAsync(CommandContext context, RexSettings settings, CancellationToken cancellationToken)
    {
        if (!RexTerminal.TryGetBlock(environment, console, out var block))
        {
            return 1;
        }

        await using var rex = await clients.CreateAsync(settings.ForceCli, cancellationToken);
        if (await rex.GetWindowLayoutAsync(block, cancellationToken) is not { } layout)
        {
            console.MarkupLine("[red]Rex doesn't know this pane.[/]");
            return 1;
        }

        console.Write(LayoutTree.Render(layout));
        return 0;
    }
}
