namespace Devlead.Rex.Client.Sample.Commands.Settings;

public sealed class SplitSettings : RexSettings
{
    [CommandArgument(0, "[command]")]
    [Description("The program to run in the new pane, and its arguments. Not with --flavor.")]
    public string[] Command { get; set; } = [];

    [CommandOption("--flavor <flavor>")]
    [Description("Open a block of this flavor instead of a terminal, such as com.superlogical.fs.browser. info types lists them.")]
    public string? Flavor { get; set; }

    [CommandOption("--options <json>")]
    [Description("The flavor's options as a JSON object, such as {\"working_dir\":\"~\"}.")]
    public string? Options { get; set; }

    [CommandOption("--host <host>")]
    [Description("Run the pane on another of the server's hosts, by its label or ID from info hosts. Needs API revision 57.")]
    public string? Host { get; set; }

    [CommandOption("--side <side>")]
    [Description("Where the new pane goes: Left, Right, Above or Below.")]
    [DefaultValue(RexSplit.Right)]
    public RexSplit Side { get; set; } = RexSplit.Right;

    [CommandOption("--ratio <percent>")]
    [Description("The new pane's share of the space, in percent.")]
    [DefaultValue(40)]
    public int Ratio { get; set; } = 40;

    [CommandOption("--label <label>")]
    [Description("The new pane's label.")]
    [DefaultValue("rexsample")]
    public string Label { get; set; } = "rexsample";

    [CommandOption("--focus")]
    [Description("Focus the new pane.")]
    public bool Focus { get; set; }

    public override ValidationResult Validate()
        => this switch
        {
            { Ratio: < 1 or > 99 } => ValidationResult.Error("--ratio must be between 1 and 99."),
            { Flavor: null, Command: [] } => ValidationResult.Error("Give a command to run, or a --flavor to open."),
            { Flavor: not null, Command: [_, ..] } => ValidationResult.Error("A --flavor block runs no command."),
            { Flavor: null, Options: not null } => ValidationResult.Error("--options goes with --flavor."),
            _ => ValidationResult.Success(),
        };
}
