namespace Devlead.Rex.Client.Sample.Commands.Settings;

public sealed class ForwardCloseSettings : ForwardSettings
{
    [CommandArgument(0, "[ids]")]
    [Description("The forwards' block IDs, as forward list shows them.")]
    public string[] Ids { get; set; } = [];

    [CommandOption("--orphaned")]
    [Description("Close the forwards whose program is gone.")]
    public bool Orphaned { get; set; }

    [CommandOption("--all")]
    [Description("Close every forward.")]
    public bool All { get; set; }

    public override ValidationResult Validate()
        => (Ids.Length > 0 ? 1 : 0) + (Orphaned ? 1 : 0) + (All ? 1 : 0) == 1
            ? ValidationResult.Success()
            : ValidationResult.Error("Give IDs, --orphaned or --all.");
}
