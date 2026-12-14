namespace Devlead.Rex.Client.Sample.Commands.Settings;

public sealed class TerminalSendSettings : TerminalSettings
{
    [CommandArgument(0, "<text>")]
    [Description("The text to paste.")]
    public string Text { get; set; } = string.Empty;

    [CommandOption("--no-enter")]
    [Description("Only paste the text, without pressing Enter.")]
    public bool NoEnter { get; set; }

    [CommandOption("-k|--key <key>")]
    [Description("A key to press after the text, such as tab or ctrl+c. Repeat for more.")]
    public string[] Keys { get; set; } = [];
}
