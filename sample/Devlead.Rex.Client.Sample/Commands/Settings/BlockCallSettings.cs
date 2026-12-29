namespace Devlead.Rex.Client.Sample.Commands.Settings;

public sealed class BlockCallSettings : TerminalSettings
{
    [CommandArgument(0, "<method>")]
    [Description("The block method's short name, such as selected, go_to or show_view.")]
    public string Method { get; set; } = string.Empty;

    [CommandArgument(1, "[args]")]
    [Description("The method's arguments as a JSON object, such as {\"path\":\"~/src\"}. Defaults to none.")]
    public string? Args { get; set; }
}
