namespace Devlead.Rex.Client.Forwarding;

/// <summary>
/// A forward through a Rex server, like ssh -L, ssh -R or ssh -A.
/// </summary>
public closed record RexForward
{
    /// <summary>The environment variable that names this machine's SSH agent.</summary>
    public const string SshAuthSockVariable = "SSH_AUTH_SOCK";

    /// <summary>
    /// rex forward -L: listens on this machine, and connects each connection to <paramref name="Target"/> from the server.
    /// </summary>
    public sealed record Local(RexSocketAddress Listen, RexSocketAddress Target) : RexForward;

    /// <summary>
    /// rex forward -R: listens on the server, and connects each connection to <paramref name="Target"/> from this machine.
    /// </summary>
    public sealed record Remote(RexSocketAddress Listen, RexSocketAddress Target) : RexForward;

    /// <summary>
    /// rex forward ssh-agent: makes the agent at <paramref name="AgentPath"/> the SSH agent of every terminal in the
    /// session, like ssh -A. A session has one at a time, and the newest wins.
    /// </summary>
    public sealed record SshAgent(string AgentPath) : RexForward;

    /// <summary>How the rex CLI writes the forward, such as -L 127.0.0.1:8080:localhost:80.</summary>
    public string Spec => this switch
    {
        Local local => $"-L {local.Listen}:{local.Target}",
        Remote remote => $"-R {remote.Listen}:{remote.Target}",
        SshAgent agent => $"ssh-agent {agent.AgentPath}",
    };

    public override string ToString() => Spec;

    /// <summary>
    /// Reads a forward as rex forward new -L takes it: [bind_address:]port:host:hostport, with a Unix socket path in
    /// place of either end.
    /// </summary>
    /// <exception cref="FormatException">The forward is malformed, or names a Unix socket here on Windows.</exception>
    public static Local ParseLocal(string value)
    {
        var (listen, target) = RexForwardParser.Parse(value, listenIsLocal: true);
        return new Local(listen, target);
    }

    /// <summary>
    /// Reads a forward as rex forward new -R takes it: [bind_address:]port:host:hostport, with a Unix socket path in
    /// place of either end.
    /// </summary>
    /// <exception cref="FormatException">The forward is malformed, or names a Unix socket here on Windows.</exception>
    public static Remote ParseRemote(string value)
    {
        var (listen, target) = RexForwardParser.Parse(value, listenIsLocal: false);
        return new Remote(listen, target);
    }

    /// <summary>The SSH agent forward for <paramref name="agentPath"/>, or for the agent SSH_AUTH_SOCK names.</summary>
    /// <exception cref="FormatException">There's no agent to forward, or this machine runs Windows.</exception>
    public static SshAgent ForSshAgent(string? agentPath = null)
    {
        if (OperatingSystem.IsWindows())
        {
            throw new FormatException("An SSH agent can't be forwarded from a machine that runs Windows.");
        }

        var path = agentPath ?? Environment.GetEnvironmentVariable(SshAuthSockVariable);
        return path is { Length: > 0 }
            ? new SshAgent(RexForwardParser.LocalPath(path))
            : throw new FormatException($"There's no SSH agent to forward: {SshAuthSockVariable} isn't set.");
    }
}
