using System.Threading.Channels;

namespace Devlead.Rex.Client.Sample.Commands.Events;

/// <summary>
/// Subscribes to events with <see cref="RexApiClient.Subscribe"/>. Attaching to this terminal's session adds its
/// session and block events to the server's own.
/// </summary>
public sealed class WatchCommand(
    IAnsiConsole console,
    RexEnvironment environment,
    RexApiConnection connection,
    ConsoleCancellation cancellation)
    : AsyncCommand<ApiConnectionSettings>
{
    private const int PayloadWidth = 100;

    public override Task<int> ExecuteAsync(CommandContext context, ApiConnectionSettings settings, CancellationToken cancellationToken)
        => cancellation.RunAsync(
            async stopping =>
            {
                await using var api = await connection.ConnectAsync(settings.Host, settings.Revision, stopping);

                // Handlers run on the connection's read loop, so hand events to a channel rather than print there.
                var events = Channel.CreateUnbounded<RexEvent>(new UnboundedChannelOptions { SingleReader = true });
                using var subscription = api.Subscribe(rexEvent => events.Writer.TryWrite(rexEvent));

                if (settings.Host is null && environment.Block is { } block)
                {
                    var resolved = await api.CallAsync(new TargetResolveRequest(["session"], [block]), stopping);
                    if (resolved.Results is [{ Target.SessionId: { } sessionId }])
                    {
                        await api.CallAsync(new SessionAttachRequest(sessionId), stopping);
                        console.MarkupLineInterpolated($"Attached to session [green]{sessionId}[/].");
                    }
                }

                console.MarkupLine("Watching events. Press Ctrl+C to stop.");
                try
                {
                    await foreach (var rexEvent in events.Reader.ReadAllAsync(stopping))
                    {
                        console.MarkupLine(Describe(rexEvent));
                    }
                }
                catch (OperationCanceledException) when (stopping.IsCancellationRequested)
                {
                }

                return 0;
            },
            cancellationToken);

    private static string Describe(RexEvent rexEvent)
    {
        var (kind, subject, payload) = rexEvent switch
        {
            RexEvent.Server server => ("server", server.Type, server.Payload),
            RexEvent.Session session => ("session", $"{session.Type} {session.SessionId}", session.Payload),
            RexEvent.Block block => ("block", $"{block.Name} {block.BlockId} from {block.CreatorName}", block.Payload),
        };

        var text = payload.ValueKind is JsonValueKind.Undefined ? string.Empty : payload.GetRawText();
        if (text.Length > PayloadWidth)
        {
            text = text[..PayloadWidth] + "...";
        }

        return $"[grey]#{rexEvent.Seq}[/] [aqua]{kind}[/] {Markup.Escape(subject)} [grey]{Markup.Escape(text)}[/]";
    }
}
