namespace Devlead.Rex.Client.Sample.Commands.Settings;

public sealed class TerminalCaptureSettings : TerminalSettings
{
    [CommandOption("--area <area>")]
    [Description("all (the default), screen for the live screen only, or cursor for everything up to the cursor. Anything but all needs API revision 41.")]
    [DefaultValue("all")]
    public string Area { get; set; } = "all";

    [CommandOption("--unwrap")]
    [Description("Join the lines the terminal wrapped.")]
    public bool Unwrap { get; set; }

    [CommandOption("--no-trim")]
    [Description("Keep the spaces at the end of each line.")]
    public bool NoTrim { get; set; }

    public override ValidationResult Validate()
        => Area is "all" or "screen" or "cursor"
            ? ValidationResult.Success()
            : ValidationResult.Error("--area must be all, screen or cursor.");
}
