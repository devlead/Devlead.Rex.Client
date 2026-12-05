namespace Devlead.Rex.Client.Forwarding;

/// <summary>
/// Where <see cref="IRexPortForwarder"/> forwards through.
/// </summary>
/// <param name="Host">
/// The server: a host's label from rex hosts, such as "Rex Angus", an address such as https://host.example.ts.net,
/// or null for the server this process runs under (REX_SERVER).
/// </param>
/// <param name="Session">
/// The session, by ID or label, that holds the forwards' blocks. Defaults to the session of this process's pane on the
/// local server, and otherwise to the server's first session.
/// </param>
public sealed record RexForwardOptions(string? Host = null, string? Session = null);
