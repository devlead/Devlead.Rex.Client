namespace Devlead.Rex.Client.Sample.Commands.Settings;

public sealed class OpenSettings : RexSettings
{
    [CommandArgument(0, "<paths>")]
    [Description("The files or folders to open. Relative paths are from the current directory.")]
    public string[] Paths { get; set; } = [];

    [CommandOption("--with <flavor>")]
    [Description("Open them with this flavor, such as com.superlogical.viewer.file, instead of the one the server picks. info types lists what each opens.")]
    public string? With { get; set; }

    [CommandOption("--side <side>")]
    [Description("Where the new pane goes: Right or Below. Leave it out to divide this pane's longer side.")]
    public RexSplit? Side { get; set; }

    [CommandOption("--index <index>")]
    [Description("Which path to show first, counting from 0. Its type picks the block.")]
    [DefaultValue(0)]
    public int Index { get; set; }

    public override ValidationResult Validate()
        => this switch
        {
            { Paths: [] } => ValidationResult.Error("Give at least one file or folder to open."),
            { Side: not (null or RexSplit.Right or RexSplit.Below) } => ValidationResult.Error("--side is Right or Below."),
            _ when Index < 0 || Index >= Paths.Length => ValidationResult.Error("--index must be one of the paths."),
            _ => ValidationResult.Success(),
        };
}
