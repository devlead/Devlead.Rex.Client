namespace Devlead.Rex.Client.Forwarding;

/// <summary>
/// Which way a forward goes, as rex forward ls shows it.
/// </summary>
public enum RexForwardDirection
{
    /// <summary>-L: listens on the client, and connects from the server.</summary>
    Local,

    /// <summary>-R or ssh-agent: listens on the server, and connects from the client.</summary>
    Remote,
}
