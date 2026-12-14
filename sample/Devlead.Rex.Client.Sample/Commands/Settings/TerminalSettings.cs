namespace Devlead.Rex.Client.Sample.Commands.Settings;

public class TerminalSettings : RexSettings
{
    [CommandOption("-b|--block <block>")]
    [Description("The terminal to use. Defaults to this pane.")]
    public string? Block { get; set; }
}
