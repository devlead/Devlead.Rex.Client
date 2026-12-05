namespace Devlead.Rex.Client.Sample.Commands.Settings;

public sealed class ForwardStartSettings : ForwardSpecSettings
{
    [CommandOption("--ssh-agent")]
    [Description("Forward this machine's SSH agent to the Rex host.")]
    public bool SshAgent { get; set; }

    public override IReadOnlyList<RexForward> GetForwards()
        => SshAgent ? [.. base.GetForwards(), RexForward.ForSshAgent()] : base.GetForwards();
}
