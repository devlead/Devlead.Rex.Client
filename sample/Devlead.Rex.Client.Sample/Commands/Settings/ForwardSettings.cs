namespace Devlead.Rex.Client.Sample.Commands.Settings;

public class ForwardSettings : ApiSettings
{
    [CommandOption("--session <session>")]
    [Description("The session, by ID or label. Defaults to the server's first.")]
    public string? Session { get; set; }

    public RexForwardOptions GetOptions() => new(Host, Session);
}
