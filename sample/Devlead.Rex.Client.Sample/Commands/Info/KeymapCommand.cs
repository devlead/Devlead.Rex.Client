namespace Devlead.Rex.Client.Sample.Commands.Info;

/// <summary>
/// Shows what each key does with <see cref="IRexClient.GetKeymapAsync"/>, as rex keymap does: the configuration file's
/// bindings, block-type ones first, then the keys of each block action, and the problems found merging them.
/// </summary>
public sealed class KeymapCommand(IAnsiConsole console, IRexClientFactory clients) : AsyncCommand<RexSettings>
{
    public override async Task<int> ExecuteAsync(CommandContext context, RexSettings settings, CancellationToken cancellationToken)
    {
        await using var rex = await clients.CreateAsync(settings.ForceCli, cancellationToken);
        var keymap = await rex.GetKeymapAsync(cancellationToken);

        var bindings = new Table().Title("Bindings").AddColumns("Keys", "Action", "Block type", "Mode", "Source");
        foreach (var binding in keymap.Bindings)
        {
            bindings.AddRow(
                Markup.Escape(string.Join(' ', binding.Keys)),
                Markup.Escape(binding.Action),
                Markup.Escape(binding.BlockType ?? string.Empty),
                Markup.Escape(binding.Mode ?? string.Empty),
                Markup.Escape(binding.Source ?? string.Empty));
        }

        var actions = new Table().Title("Block action keys").AddColumns("Action", "Keys");
        foreach (var action in keymap.Actions.Where(action => action.Keys.Count > 0))
        {
            actions.AddRow(
                Markup.Escape(action.Name),
                Markup.Escape(string.Join(", ", action.Keys.Select(key => key.Title is { } title ? $"{key.Key} {title}" : key.Key))));
        }

        console.Write(bindings);
        console.Write(actions);
        foreach (var diagnostic in keymap.Diagnostics)
        {
            console.MarkupLineInterpolated($"{(diagnostic.IsError ? "[red]" : "[yellow]")}{diagnostic}[/]");
        }

        console.MarkupLineInterpolated(
            $"[grey]{keymap.Actions.Count} actions; {keymap.ConfigPath ?? "no configuration file"} loaded {keymap.ConfigGeneration} times; through {rex.Transport}.[/]");
        return 0;
    }
}
