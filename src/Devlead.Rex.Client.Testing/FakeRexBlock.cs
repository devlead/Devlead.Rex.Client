namespace Devlead.Rex.Client.Testing;

/// <summary>
/// A pane in a <see cref="FakeRexServer"/>.
/// </summary>
/// <param name="BlockId">Its id, numbered in creation order so snapshots stay the same.</param>
/// <param name="WindowId">The window (tab) it's in.</param>
/// <param name="Label">Its title.</param>
/// <param name="Command">The command it runs, empty for a shell.</param>
/// <param name="WorkingDirectory">Where the command runs.</param>
/// <param name="Owned">Whether the connection that created it still owns it, which keeps it at 80x24.</param>
public sealed record FakeRexBlock(
    string BlockId,
    string WindowId,
    string Label,
    IReadOnlyList<string> Command,
    string? WorkingDirectory,
    bool Owned);
