namespace Devlead.Rex.Client.Sample.Commands.Layout;

/// <summary>
/// Opens one pane beside this one with <see cref="IRexClient.SplitAsync(string, RexSplit, int, string, bool, string, IReadOnlyList{string}, CancellationToken)"/>,
/// or with <see cref="IRexClient.NewBlockAsync"/> for a block of another flavor or one on another host.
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
        string opened;
        if (settings is { Flavor: null, Host: null })
        {
            opened = await rex.SplitAsync(
                block,
                settings.Side,
                settings.Ratio,
                settings.Label,
                settings.Focus,
                Environment.CurrentDirectory,
                settings.Command,
                cancellationToken);
        }
        else
        {
            using var options = settings.Options is { } json ? JsonDocument.Parse(json) : null;

            // A terminal on another host starts in that host's default directory, as this one's may not exist there.
            var workingDirectory = settings.Host is null ? Environment.CurrentDirectory : null;
            RexLayout layout = settings.Flavor is { } flavor
                ? new RexLayout.Block(flavor, settings.Label, options?.RootElement.Clone())
                : new RexLayout.Terminal(settings.Label, settings.Command, workingDirectory);
            opened = await rex.NewBlockAsync(block, settings.Side, settings.Ratio / 100.0, layout, settings.Host, settings.Focus, cancellationToken);
        }

        var where = settings.Host is { } host ? $" on {host}" : string.Empty;
        console.MarkupLineInterpolated(
            $"Opened [green]{opened}[/]{where} {settings.Side.ToString().ToLowerInvariant()} of this pane, through the {rex.Transport}.");
        return 0;
    }
}
