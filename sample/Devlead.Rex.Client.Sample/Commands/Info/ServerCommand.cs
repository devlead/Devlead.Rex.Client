using Devlead.Rex.Client.Cli;

namespace Devlead.Rex.Client.Sample.Commands.Info;

/// <summary>
/// Shows the server's status with <see cref="IRexClient.GetServerStatusAsync"/>, as rex server status does: through a
/// <see cref="RexApiRexClient"/> on the chosen host, or the rex CLI with --cli.
/// </summary>
public sealed class ServerCommand(IAnsiConsole console, RexApiConnection connection, RexCliClient cli, ILoggerFactory loggerFactory)
    : AsyncCommand<ServerSettings>
{
    public override async Task<int> ExecuteAsync(CommandContext context, ServerSettings settings, CancellationToken cancellationToken)
    {
        await using var rex = settings.ForceCli
            ? (IRexClient)cli
            : new RexApiRexClient(
                await connection.ConnectAsync(settings.Host, settings.Revision, cancellationToken),
                cli,
                loggerFactory.CreateLogger<RexApiRexClient>());
        var status = await rex.GetServerStatusAsync(cancellationToken);

        var grid = new Grid().AddColumn(new GridColumn().NoWrap()).AddColumn();
        Row("Version", status.RexVersion);
        Row("API revision", status.ApiMinRevision is { } minimum ? $"{status.ApiRevision} (oldest {minimum})" : $"{status.ApiRevision}");
        Row("Process", status.Pid?.ToString(CultureInfo.InvariantCulture) ?? "unknown");
        Row("Started", status.StartedAt?.ToString("u", CultureInfo.InvariantCulture) ?? "unknown");
        Row("Sessions", status.SessionCount.ToString(CultureInfo.InvariantCulture));
        Row("Exits when empty", status.ExitEmpty ? "yes" : "no");
        Row("Tailscale", status.Tailscale switch
        {
            null => "unknown",
            { HttpsUrl: { } url } tailscale => $"{tailscale.State} · {url}",
            { DnsName: { } name } tailscale => $"{tailscale.State} · {name}",
            var tailscale => tailscale.State,
        });
        foreach (var listener in status.Listeners)
        {
            Row("Listens on", $"{listener.Endpoint} ({listener.Transport}{(listener.Primary ? ", primary" : string.Empty)})");
        }

        console.Write(grid);
        console.MarkupLineInterpolated($"[grey]Through {rex.Transport}, API revision {await rex.GetApiRevisionAsync(cancellationToken)}.[/]");
        return 0;

        void Row(string name, string value) => grid.AddRow(new Text(name, new Style(Color.Grey)), new Text(value));
    }
}
