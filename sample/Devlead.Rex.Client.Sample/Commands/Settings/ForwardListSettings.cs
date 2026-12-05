namespace Devlead.Rex.Client.Sample.Commands.Settings;

public sealed class ForwardListSettings : ForwardSettings
{
    [CommandOption("--all-sessions")]
    [Description("List the forwards in every session.")]
    public bool AllSessions { get; set; }
}
