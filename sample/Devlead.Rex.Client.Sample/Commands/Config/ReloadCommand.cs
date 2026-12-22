namespace Devlead.Rex.Client.Sample.Commands.Config;

/// <summary>
/// Makes the server read init.lua again with <see cref="IRexClient.ReloadConfigAsync"/>, as rex config reload does, and
/// lists the problems it found.
/// </summary>
public sealed class ReloadCommand(IAnsiConsole console, IRexClientFactory clients) : AsyncCommand<RexSettings>
{
    public override async Task<int> ExecuteAsync(CommandContext context, RexSettings settings, CancellationToken cancellationToken)
    {
        await using var rex = await clients.CreateAsync(settings.ForceCli, cancellationToken);
        var reload = await rex.ReloadConfigAsync(cancellationToken);

        console.MarkupLineInterpolated($"Reloaded the configuration, generation [green]{reload.Generation}[/], through the {rex.Transport}.");
        foreach (var diagnostic in reload.Diagnostics)
        {
            var color = diagnostic.IsError ? "red" : "yellow";
            console.MarkupLineInterpolated($"[{color}]{diagnostic.ToString()}[/]");
        }

        return reload.HasErrors ? 1 : 0;
    }
}
