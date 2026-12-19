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

        if (status.Pairing is { } pairing)
        {
            Row("Pairing", pairing.Error is { } error ? $"{pairing.State} · {error}" : pairing.State);
        }

        foreach (var plugin in status.Plugins)
        {
            var state = plugin.Running ? $"running, pid {plugin.Pid}" : $"{plugin.State}: {plugin.Reason}";
            var lastError = plugin.LastError is { } error ? $" · last error: {error}" : string.Empty;
            Row("Plugin", $"{plugin.Name} {plugin.Version} · {state}{lastError}");
        }

        foreach (var network in status.NetworkPlugins)
        {
            var detail = network.AuthUrl ?? network.Error ?? network.Address;
            Row("Network plugin", $"rex-net-{network.Network} ({string.Join(", ", network.Addresses)}) · {network.State}{(detail is null ? string.Empty : $" · {detail}")}");
        }

        if (status.DevicePolicy is { Managed: true } policy)
        {
            var off = policy.Features.Where(feature => !feature.Value.Allowed).Select(feature => feature.Key).ToList();
            var by = policy.ManagedBy is { } organization ? $" by {organization}" : string.Empty;
            Row("Device policy", $"managed{by}{(off.Count > 0 ? $" · turns off {string.Join(", ", off)}" : string.Empty)}");
        }

        console.Write(grid);
        console.MarkupLineInterpolated($"[grey]Through {rex.Transport}, API revision {await rex.GetApiRevisionAsync(cancellationToken)}.[/]");
        return 0;

        void Row(string name, string value) => grid.AddRow(new Text(name, new Style(Color.Grey)), new Text(value));
    }
}
