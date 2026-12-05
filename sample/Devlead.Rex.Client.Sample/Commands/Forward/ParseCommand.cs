namespace Devlead.Rex.Client.Sample.Commands.Forward;

/// <summary>
/// Parses ssh-style specs with <see cref="RexForward.ParseLocal"/> and <see cref="RexForward.ParseRemote"/>. Needs no
/// server, so the build's integration test runs it.
/// </summary>
public sealed class ParseCommand(IAnsiConsole console) : Command<ForwardSpecSettings>
{
    public override int Execute(CommandContext context, ForwardSpecSettings settings, CancellationToken cancellationToken)
    {
        var table = new Table().AddColumns("Spec", "Direction", "Listen", "Target");
        foreach (var forward in settings.GetForwards())
        {
            var (direction, listen, target) = forward switch
            {
                RexForward.Local local => ("Local", Describe(local.Listen), Describe(local.Target)),
                RexForward.Remote remote => ("Remote", Describe(remote.Listen), Describe(remote.Target)),
                RexForward.SshAgent agent => ("SSH agent", "-", agent.AgentPath),
            };

            table.AddRow(Markup.Escape(forward.Spec), direction, Markup.Escape(listen), Markup.Escape(target));
        }

        console.Write(table);
        return 0;
    }

    private static string Describe(RexSocketAddress address)
        => address switch
        {
            RexSocketAddress.Tcp tcp => $"TCP {tcp}",
            RexSocketAddress.UnixSocket socket => $"Unix socket {socket}",
        };
}
