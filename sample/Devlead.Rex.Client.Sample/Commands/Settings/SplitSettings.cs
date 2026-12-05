namespace Devlead.Rex.Client.Sample.Commands.Settings;

public sealed class SplitSettings : RexSettings
{
    [CommandArgument(0, "<command>")]
    [Description("The program to run in the new pane, and its arguments.")]
    public string[] Command { get; set; } = [];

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
        => Ratio is < 1 or > 99
            ? ValidationResult.Error("--ratio must be between 1 and 99.")
            : ValidationResult.Success();
}
