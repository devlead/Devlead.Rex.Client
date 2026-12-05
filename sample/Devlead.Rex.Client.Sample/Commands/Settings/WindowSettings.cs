namespace Devlead.Rex.Client.Sample.Commands.Settings;

public sealed class WindowSettings : RexSettings
{
    [CommandOption("--label <label>")]
    [Description("The new tab's label.")]
    [DefaultValue("rexsample")]
    public string Label { get; set; } = "rexsample";

    [CommandOption("--pause <milliseconds>")]
    [Description("How long to wait between steps, so each one can be seen.")]
    [DefaultValue(1500)]
    public int Pause { get; set; } = 1500;

    [CommandOption("--keep")]
    [Description("Leave the tab open at the end.")]
    public bool Keep { get; set; }
}
