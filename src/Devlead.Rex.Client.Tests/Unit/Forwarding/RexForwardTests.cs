using TUnit.Core.Enums;
using Devlead.Rex.Client.Forwarding;

namespace Devlead.Rex.Client.Tests.Unit.Forwarding;

public class RexForwardTests
{
    [Test]
    public async Task ParseLocal_Reads_Forwards_As_Rex_Forward_New_Does()
    {
        // Given
        string[] values =
        [
            "8080:localhost:80",
            "*:8080:localhost:80",
            "0.0.0.0:0:db.internal:5432",
            "[::1]:8080:[::1]:80",
            "8080:/run/app.sock",
            "8080:~/app.sock",
            "80",
            "a:8080:b:80:c",
            ":8080:localhost:80",
            "8080:localhost:0",
            "70000:localhost:80",
            "8080:localhost:http",
            "8080:relative/app.sock",
            "[::1:8080:localhost:80",
        ];

        // When
        var parsed = values.ToDictionary(value => value, value => Describe(() => RexForward.ParseLocal(value)));

        // Then
        await Verify(parsed);
    }

    [Test]
    public async Task ParseRemote_Reads_Forwards_As_Rex_Forward_New_Does()
    {
        // Given
        string[] values =
        [
            "0:localhost:3000",
            "*:8080:localhost:3000",
            "/run/user/1000/app.sock:localhost:3000",
            "~/app.sock:localhost:3000",
            "0:[::1]:3000",
            "app.sock:localhost:3000",
            "8080:localhost",
        ];

        // When
        var parsed = values.ToDictionary(value => value, value => Describe(() => RexForward.ParseRemote(value)));

        // Then
        await Verify(parsed);
    }

    [Test]
    [RunOn(OS.Windows)]
    public async Task Parse_Refuses_Unix_Sockets_On_This_Machine_On_Windows()
    {
        // Given
        string[] values = ["/tmp/app.sock:localhost:80", "~/app.sock:localhost:80"];

        // When
        var parsed = new
        {
            Local = values.ToDictionary(value => value, value => Describe(() => RexForward.ParseLocal(value))),
            Remote = Describe(() => RexForward.ParseRemote("8080:/tmp/app.sock")),
            SshAgent = Describe(() => RexForward.ForSshAgent("/tmp/agent.sock")),
        };

        // Then
        await Verify(parsed);
    }

    [Test]
    [ExcludeOn(OS.Windows)]
    public async Task Parse_Makes_Unix_Sockets_On_This_Machine_Full_Paths()
    {
        // Given
        var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);

        // When
        var local = RexForward.ParseLocal("~/sockets/app.sock:localhost:80");
        var remote = RexForward.ParseRemote("8080:./relative.sock");
        var agent = RexForward.ForSshAgent("~/agent.sock");

        // Then
        await Assert.That(local.Listen).IsEqualTo(new RexSocketAddress.UnixSocket(Path.Join(home, "sockets/app.sock")));
        await Assert.That(remote.Target).IsEqualTo(new RexSocketAddress.UnixSocket(Path.GetFullPath("relative.sock")));
        await Assert.That(agent.AgentPath).IsEqualTo(Path.Join(home, "agent.sock"));
    }

    [Test]
    public async Task Spec_Writes_The_Forward_As_The_Rex_CLI_Takes_It()
    {
        // Given
        RexForward[] forwards =
        [
            new RexForward.Local(new RexSocketAddress.Tcp("127.0.0.1", 8080), new RexSocketAddress.Tcp("::1", 80)),
            new RexForward.Remote(new RexSocketAddress.UnixSocket("~/app.sock"), new RexSocketAddress.Tcp("localhost", 3000)),
            new RexForward.SshAgent("/run/agent.sock"),
        ];

        // When
        var specs = forwards.Select(forward => forward.Spec);

        // Then
        await Verify(specs);
    }

    private static string Describe(Func<RexForward> parse)
    {
        try
        {
            var forward = parse();
            return forward switch
            {
                RexForward.Local local => $"{forward.Spec} (listen {local.Listen.GetType().Name}, target {local.Target.GetType().Name})",
                RexForward.Remote remote => $"{forward.Spec} (listen {remote.Listen.GetType().Name}, target {remote.Target.GetType().Name})",
                _ => forward.Spec,
            };
        }
        catch (FormatException ex)
        {
            return $"FormatException: {ex.Message}";
        }
    }
}
