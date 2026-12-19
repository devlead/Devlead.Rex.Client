namespace Devlead.Rex.Client.Sample.Commands.Info;

/// <summary>
/// Lists the kinds of block the server can make with <see cref="IRexClient.GetBlockTypesAsync"/>, as rex block types
/// does: the flavors layout split --flavor takes.
/// </summary>
public sealed class TypesCommand(IAnsiConsole console, IRexClientFactory clients) : AsyncCommand<RexSettings>
{
    public override async Task<int> ExecuteAsync(CommandContext context, RexSettings settings, CancellationToken cancellationToken)
    {
        await using var rex = await clients.CreateAsync(settings.ForceCli, cancellationToken);
        var types = await rex.GetBlockTypesAsync(cancellationToken);

        var table = new Table().AddColumns("Flavor", "Title", "State", "Terminal", "Description");
        foreach (var type in types)
        {
            table.AddRow(
                Markup.Escape(type.Flavor),
                Markup.Escape(type.Title),
                type.Available ? "[green]available[/]" : $"[red]{Markup.Escape(type.Reason ?? "unavailable")}[/]",
                type.HasTerminal ? "yes" : string.Empty,
                Markup.Escape(type.Description));
        }

        console.Write(table);
        console.MarkupLineInterpolated($"[grey]Through {rex.Transport}.[/]");
        return 0;
    }
}
