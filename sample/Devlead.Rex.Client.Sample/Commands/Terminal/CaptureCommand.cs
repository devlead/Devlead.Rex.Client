namespace Devlead.Rex.Client.Sample.Commands.Terminal;

/// <summary>
/// Prints a terminal's text with <see cref="IRexClient.CaptureAsync"/>. A whole capture works on any revision; an area
/// needs 41, and an older server answers with <see cref="RexUnsupportedException"/>, shown here as it comes.
/// </summary>
public sealed class CaptureCommand(IAnsiConsole console, RexEnvironment environment, IRexClientFactory clients)
    : AsyncCommand<TerminalCaptureSettings>
{
    public override async Task<int> ExecuteAsync(CommandContext context, TerminalCaptureSettings settings, CancellationToken cancellationToken)
    {
        if (settings.Block is not { } block && !RexTerminal.TryGetBlock(environment, console, out block))
        {
            return 1;
        }

        RexCaptureArea? area = settings.Area switch
        {
            "screen" => new RexCaptureArea.LiveScreen(),
            "cursor" => new RexCaptureArea.UpToCursor(),
            _ => null,
        };

        await using var rex = await clients.CreateAsync(settings.ForceCli, cancellationToken);
        try
        {
            var text = await rex.CaptureAsync(block, new RexCapture(!settings.NoTrim, settings.Unwrap, area), cancellationToken);
            console.Write(new Text(text));
            console.WriteLine();
            console.MarkupLineInterpolated($"[grey]{text.Length} characters through {rex.Transport}, API revision {await rex.GetApiRevisionAsync(cancellationToken)}.[/]");
            return 0;
        }
        catch (RexUnsupportedException ex)
        {
            console.MarkupLineInterpolated($"[red]{ex.Message}[/]");
            return 1;
        }
    }
}
