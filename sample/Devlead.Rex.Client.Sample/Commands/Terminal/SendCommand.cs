namespace Devlead.Rex.Client.Sample.Commands.Terminal;

/// <summary>
/// Types into a terminal with <see cref="IRexClient.SendInputAsync"/>, which needs API revision 41. It checks
/// <see cref="IRexClient.SupportsAsync"/> first, so an older server gets a message instead of an exception.
/// </summary>
public sealed class SendCommand(IAnsiConsole console, RexEnvironment environment, IRexClientFactory clients)
    : AsyncCommand<TerminalSendSettings>
{
    public override async Task<int> ExecuteAsync(CommandContext context, TerminalSendSettings settings, CancellationToken cancellationToken)
    {
        if (settings.Block is not { } block && !RexTerminal.TryGetBlock(environment, console, out block))
        {
            return 1;
        }

        await using var rex = await clients.CreateAsync(settings.ForceCli, cancellationToken);
        if (!await rex.SupportsAsync(RexApiFeature.TerminalInput, cancellationToken))
        {
            console.MarkupLineInterpolated(
                $"[red]{rex.Transport} uses API revision {await rex.GetApiRevisionAsync(cancellationToken)}; sending input needs {RexApiFeature.TerminalInput.Revision}.[/]");
            return 1;
        }

        List<RexInput> parts = settings.NoEnter ? [new RexInput.Paste(settings.Text)] : [.. RexInput.Submit(settings.Text)];
        parts.AddRange(settings.Keys.Select(key => new RexInput.Key(key)));
        await rex.SendInputAsync(block, parts, cancellationToken);

        console.MarkupLineInterpolated($"[grey]Sent {parts.Count} parts to {block} through {rex.Transport}.[/]");
        return 0;
    }
}
