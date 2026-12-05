namespace Devlead.Rex.Client.Sample.Commands.Layout;

/// <summary>
/// Opens one pane beside this one with <see cref="IRexClient.SplitAsync(string, RexSplit, int, string, bool, string, IReadOnlyList{string}, CancellationToken)"/>.
/// </summary>
public sealed class SplitCommand(IAnsiConsole console, RexEnvironment environment, IRexClientFactory clients)
    : AsyncCommand<SplitSettings>
{
    public override async Task<int> ExecuteAsync(CommandContext context, SplitSettings settings, CancellationToken cancellationToken)
    {
        if (!RexTerminal.TryGetBlock(environment, console, out var block))
        {
            return 1;
        }

        await using var rex = await clients.CreateAsync(settings.ForceCli, cancellationToken);
        var opened = await rex.SplitAsync(
            block,
            settings.Side,
            settings.Ratio,
            settings.Label,
            settings.Focus,
            Environment.CurrentDirectory,
            settings.Command,
            cancellationToken);

        console.MarkupLineInterpolated($"Opened [green]{opened}[/] {settings.Side.ToString().ToLowerInvariant()} of this pane, through the {rex.Transport}.");
        return 0;
    }
}
