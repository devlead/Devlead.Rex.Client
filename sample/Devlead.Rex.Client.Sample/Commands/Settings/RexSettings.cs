namespace Devlead.Rex.Client.Sample.Commands.Settings;

public class RexSettings : CommandSettings
{
    [CommandOption("--cli")]
    [Description("Use the rex CLI, even when the Rex API can be reached.")]
    public bool ForceCli { get; set; }
}
