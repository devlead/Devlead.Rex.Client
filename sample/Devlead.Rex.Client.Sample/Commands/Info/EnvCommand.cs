namespace Devlead.Rex.Client.Sample.Commands.Info;

/// <summary>
/// Shows the variables Rex sets in its terminals, and which transport <see cref="IRexClientFactory"/> picks: the API
/// over the server's pipe or socket, or the rex CLI.
/// </summary>
public sealed class EnvCommand(IAnsiConsole console, RexEnvironment environment, IRexClientFactory clients)
    : AsyncCommand<RexSettings>
{
    public override async Task<int> ExecuteAsync(CommandContext context, RexSettings settings, CancellationToken cancellationToken)
    {
        var table = new Table().AddColumns("Name", "Value");
        table.AddRow(RexEnvironment.BlockVariable, Markup.Escape(environment.Block ?? "(not set)"));
        table.AddRow(RexEnvironment.ServerVariable, Markup.Escape(environment.Server ?? "(not set)"));
        table.AddRow(
            "Endpoint",
            RexEndpoint.TryParse(environment.Server, out var endpoint) ? Markup.Escape($"{endpoint} ({endpoint.DisplayName})") : "(none)");

        if (environment.Block is null)
        {
            console.Write(table);
            console.MarkupLine("[yellow]Not in a Rex terminal, so there's no transport to pick.[/]");
            return 0;
        }

        await using var rex = await clients.CreateAsync(settings.ForceCli, cancellationToken);
        table.AddRow("Transport", Markup.Escape(rex.Transport));
        console.Write(table);
        return 0;
    }
}
