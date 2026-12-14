namespace Devlead.Rex.Client.Sample.Commands.Info;

/// <summary>
/// Lists sessions with a request <see cref="IRexClient"/> doesn't wrap, through <see cref="RexApiClient.CallAsync"/>.
/// </summary>
public sealed class SessionsCommand(IAnsiConsole console, RexApiConnection connection) : AsyncCommand<ApiConnectionSettings>
{
    public override async Task<int> ExecuteAsync(CommandContext context, ApiConnectionSettings settings, CancellationToken cancellationToken)
    {
        await using var api = await connection.ConnectAsync(settings.Host, settings.Revision, cancellationToken);
        var response = await api.CallAsync(new SessionListRequest(), cancellationToken);

        var table = new Table().AddColumns("Session", "Label");
        foreach (var session in response.Sessions ?? [])
        {
            table.AddRow(Markup.Escape(session.SessionId), Markup.Escape(session.Label));
        }

        console.Write(table);
        console.MarkupLineInterpolated($"[grey]API revision {api.ServerApiRevision}, set to {api.Revision}[/]");
        return 0;
    }
}
