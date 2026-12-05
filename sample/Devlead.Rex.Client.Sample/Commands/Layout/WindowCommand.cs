namespace Devlead.Rex.Client.Sample.Commands.Layout;

/// <summary>
/// Opens a tab from a <see cref="RexLayout"/> tree in one call, reads it back, then works with its panes: labels,
/// zoom, swap and focus. Each pane runs the sample itself, so the layout works the same on every OS.
/// </summary>
public sealed class WindowCommand(IAnsiConsole console, RexEnvironment environment, IRexClientFactory clients)
    : AsyncCommand<WindowSettings>
{
    public override async Task<int> ExecuteAsync(CommandContext context, WindowSettings settings, CancellationToken cancellationToken)
    {
        if (!RexTerminal.TryGetBlock(environment, console, out var block))
        {
            return 1;
        }

        // A status pane over two panes side by side. The environment pane stays open after its command ends.
        var layout = new RexLayout.Split(
            RexDirection.Vertical,
            0.3,
            new RexLayout.Terminal("Status", RexTerminal.Sample("status", "report", "--steps", "20")),
            new RexLayout.Split(
                RexDirection.Horizontal,
                0.5,
                new RexLayout.Terminal("Events", RexTerminal.Sample("events", "watch")),
                new RexLayout.Terminal(
                    "Environment",
                    RexTerminal.Sample("info", "env"),
                    Environment.CurrentDirectory,
                    new RexTerminalOptions { KeepOpen = true, Environment = new Dictionary<string, string> { ["REXSAMPLE_PANE"] = "environment" } })));

        await using var rex = await clients.CreateAsync(settings.ForceCli, cancellationToken);
        var window = await rex.NewWindowAsync(block, settings.Label, layout, focus: true, cancellationToken);
        console.MarkupLineInterpolated($"Opened tab [green]{window.WindowId}[/] with {window.BlockIds.Count} panes, through the {rex.Transport}.");
        await ShowAsync(rex, window.BlockIds[0], cancellationToken);

        var (status, events, env) = (window.BlockIds[0], window.BlockIds[1], window.BlockIds[2]);
        await StepAsync("Relabelling the tab and a pane", settings, cancellationToken);
        await rex.SetWindowLabelAsync(status, settings.Label + " (relabelled)", cancellationToken);
        await rex.SetBlockLabelAsync(env, "Env", cancellationToken);

        await StepAsync("Zooming the events pane", settings, cancellationToken);
        var zoomed = await rex.ZoomBlockAsync(events, zoom: true, cancellationToken);
        console.MarkupLineInterpolated($"Zoomed: {zoomed}");

        await StepAsync("Unzooming, then swapping the bottom panes", settings, cancellationToken);
        await rex.ZoomBlockAsync(events, zoom: false, cancellationToken);
        await rex.SwapBlocksAsync(events, env, cancellationToken);

        await StepAsync("Focusing the status pane", settings, cancellationToken);
        await rex.FocusBlockAsync(status, cancellationToken);
        await ShowAsync(rex, status, cancellationToken);

        if (settings.Keep)
        {
            return 0;
        }

        await StepAsync("Closing the tab", settings, cancellationToken);
        await rex.CloseWindowAsync(status, cancellationToken);
        await rex.FocusBlockAsync(block, cancellationToken);
        return 0;
    }

    private async Task ShowAsync(IRexClient rex, string blockId, CancellationToken cancellationToken)
    {
        if (await rex.GetWindowLayoutAsync(blockId, cancellationToken) is { } layout)
        {
            console.Write(LayoutTree.Render(layout));
        }
    }

    private async Task StepAsync(string step, WindowSettings settings, CancellationToken cancellationToken)
    {
        await Task.Delay(settings.Pause, cancellationToken);
        console.MarkupLineInterpolated($"[grey]{step}...[/]");
    }
}
