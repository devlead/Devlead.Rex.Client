namespace Devlead.Rex.Client.Sample.Commands.Settings;

public class ForwardSpecSettings : ForwardSettings
{
    [CommandOption("-L|--local <spec>")]
    [Description("Listen here and connect from the Rex host, as ssh -L: [bind:]port:host:hostport or a socket path.")]
    public string[] Local { get; set; } = [];

    [CommandOption("-R|--remote <spec>")]
    [Description("Listen on the Rex host and connect from here, as ssh -R: [bind:]port:host:hostport or a socket path.")]
    public string[] Remote { get; set; } = [];

    /// <summary>The forwards the specs describe.</summary>
    /// <remarks>A method, not a property: Spectre reads properties while it binds the settings, before validation.</remarks>
    public virtual IReadOnlyList<RexForward> GetForwards()
        => [.. Local.Select(RexForward.ParseLocal), .. Remote.Select(RexForward.ParseRemote)];

    public override ValidationResult Validate()
    {
        try
        {
            return GetForwards().Count == 0
                ? ValidationResult.Error("Give at least one forward.")
                : ValidationResult.Success();
        }
        catch (FormatException ex)
        {
            return ValidationResult.Error(ex.Message);
        }
    }
}
