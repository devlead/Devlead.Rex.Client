namespace Devlead.Rex.Client.Sample.Commands.Settings;

public sealed class StatusReportSettings : CommandSettings
{
    [CommandOption("--steps <count>")]
    [Description("How many steps of work to report.")]
    [DefaultValue(5)]
    public int Steps { get; set; } = 5;

    [CommandOption("--delay <milliseconds>")]
    [Description("How long each step takes.")]
    [DefaultValue(800)]
    public int Delay { get; set; } = 800;

    public override ValidationResult Validate()
        => Steps < 1
            ? ValidationResult.Error("--steps must be at least 1.")
            : ValidationResult.Success();
}
