namespace Devlead.Rex.Client.Sample.Commands.Info;

/// <summary>
/// Lists the hosts the server knows, the names <c>--host</c> takes, through <see cref="RexApiClient.CallAsync"/>.
/// </summary>
public sealed class HostsCommand(IAnsiConsole console, RexApiConnection connection) : AsyncCommand<ApiConnectionSettings>
{
    public override async Task<int> ExecuteAsync(CommandContext context, ApiConnectionSettings settings, CancellationToken cancellationToken)
    {
        await using var api = await connection.ConnectAsync(settings.Host, settings.Revision, cancellationToken);
        var response = await api.CallAsync(new HostsListRequest(), cancellationToken);

        var table = new Table().AddColumns("Host", "Endpoints", "ID");
        foreach (var host in response.Hosts ?? [])
        {
            table.AddRow(Markup.Escape(host.Label), Markup.Escape(string.Join(", ", host.Endpoints ?? [])), Markup.Escape(host.Id ?? string.Empty));
        }

        console.Write(table);
        return 0;
    }
}
