namespace Devlead.Rex.Client;

/// <summary>
/// A block and its label.
/// </summary>
/// <param name="BlockId">The block's ID.</param>
/// <param name="Label">The title Rex shows.</param>
/// <param name="Flavor">Its flavor, such as com.superlogical.terminal.shell, when the server said.</param>
/// <param name="Host">
/// The host it runs on, as the ID of a record from rex hosts, such as host:&lt;uuid&gt;. Null when it runs on the
/// session's own server, and on servers before Rex 1.1.0-preview.1.
/// </param>
public sealed record RexBlock(string BlockId, string Label, string? Flavor = null, string? Host = null);
