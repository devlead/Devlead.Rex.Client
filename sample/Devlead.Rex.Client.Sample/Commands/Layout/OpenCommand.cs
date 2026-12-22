namespace Devlead.Rex.Client.Sample.Commands.Layout;

/// <summary>
/// Opens files or folders in a pane beside this one with <see cref="IRexClient.OpenItemsAsync"/>, as Enter in the file
/// browser does: the server picks the block by type, such as the file viewer for a CSV.
/// </summary>
public sealed class OpenCommand(IAnsiConsole console, RexEnvironment environment, IRexClientFactory clients)
    : AsyncCommand<OpenSettings>
{
    public override async Task<int> ExecuteAsync(CommandContext context, OpenSettings settings, CancellationToken cancellationToken)
    {
        if (!RexTerminal.TryGetBlock(environment, console, out var block))
        {
            return 1;
        }

        await using var rex = await clients.CreateAsync(settings.ForceCli, cancellationToken);
        var opened = await rex.OpenItemsAsync(
            block,
            settings.Paths,
            new RexOpenOptions(settings.Index, settings.With, settings.Side),
            cancellationToken);

        console.MarkupLineInterpolated(
            $"Opened [green]{opened.BlockId}[/], a {opened.Flavor} block for {opened.MediaType}, through the {rex.Transport}.");
        return 0;
    }
}
