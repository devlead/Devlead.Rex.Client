namespace Devlead.Rex.Client.Sample.Commands.Settings;

public class ApiSettings : CommandSettings
{
    [CommandOption("--host <host>")]
    [Description("A label from rex hosts, or an address. Defaults to the server this terminal belongs to.")]
    public string? Host { get; set; }
}
