namespace Devlead.Rex.Client.Sample.Commands.Forward;

/// <summary>
/// Lists forwards with <see cref="IRexPortForwarder.ListAsync"/>, including ones other programs started.
/// </summary>
public sealed class ListCommand(IAnsiConsole console, IRexPortForwarder forwarder) : AsyncCommand<ForwardListSettings>
{
    public override async Task<int> ExecuteAsync(CommandContext context, ForwardListSettings settings, CancellationToken cancellationToken)
    {
        var forwards = await forwarder.ListAsync(settings.GetOptions(), settings.AllSessions, cancellationToken);

        var table = new Table().AddColumns("Block", "State", "Direction", "Listen", "Connect", "Client", "Connections");
        foreach (var forward in forwards)
        {
            table.AddRow(
                Markup.Escape(forward.BlockId),
                forward.State.ToString(),
                forward.Direction.ToString(),
                Markup.Escape(forward.Listen),
                Markup.Escape(forward.Connect),
                Markup.Escape(forward.ClientLabel ?? forward.Client ?? "-"),
                forward.Connections.ToString(CultureInfo.InvariantCulture));
        }

        console.Write(table);
        return 0;
    }
}
