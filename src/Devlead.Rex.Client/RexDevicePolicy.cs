namespace Devlead.Rex.Client;

/// <summary>What the machine's device policy allows, in <see cref="RexServerStatus.DevicePolicy"/>.</summary>
/// <param name="Managed">Whether the machine has a device policy.</param>
/// <param name="ManagedBy">The organization that manages the machine, for display.</param>
/// <param name="MinimumVersion">The oldest Rex version that may use remote features.</param>
/// <param name="Features">
/// Each feature the policy covers, by its name in rex server status: remote_access, tailscale, anonymous, pairing and
/// network_plugins.
/// </param>
public sealed record RexDevicePolicy(
    bool Managed,
    string? ManagedBy,
    string? MinimumVersion,
    IReadOnlyDictionary<string, RexPolicyFeature> Features)
{
    /// <summary>Whether the policy allows <paramref name="feature"/>; true for a feature it doesn't mention.</summary>
    public bool Allows(string feature) => !Features.TryGetValue(feature, out var rule) || rule.Allowed;
}
