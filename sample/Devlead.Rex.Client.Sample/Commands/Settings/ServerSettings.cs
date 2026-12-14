namespace Devlead.Rex.Client.Sample.Commands.Settings;

/// <summary>Settings for info server, which reads the status through the Rex API, or the rex CLI with --cli.</summary>
public sealed class ServerSettings : ApiConnectionSettings
{
    [CommandOption("--cli")]
    [Description("Use the rex CLI, which reads this terminal's server, instead of the Rex API.")]
    public bool ForceCli { get; set; }

    public override ValidationResult Validate()
        => ForceCli && (Host is not null || RevisionText is not null)
            ? ValidationResult.Error("--cli reads this terminal's server; leave out --host and --revision.")
            : base.Validate();
}
