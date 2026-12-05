namespace Devlead.Rex.Client.Tests;

/// <summary>
/// Layouts the layout tests open.
/// </summary>
public static class LayoutSamples
{
    /// <summary>
    /// A status line over a menu beside a shell: three terminals in two nested splits, using every terminal option.
    /// </summary>
    public static RexLayout Panes { get; } = new RexLayout.Split(
        RexDirection.Vertical,
        0.25,
        new RexLayout.Terminal("Status", ["myapp", "status"], "/work"),
        new RexLayout.Split(
            RexDirection.Horizontal,
            0.6,
            new RexLayout.Terminal(
                "Menu",
                ["myapp", "menu"],
                "/work",
                new RexTerminalOptions { Environment = new Dictionary<string, string> { ["MYAPP_Mode"] = "tour" }, KeepOpen = true }),
            new RexLayout.Terminal("Shell", ["git", "status"], Options: new RexTerminalOptions { Shell = "pwsh", Interactive = true })));
}
