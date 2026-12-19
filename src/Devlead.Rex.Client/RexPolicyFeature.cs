namespace Devlead.Rex.Client;

/// <summary>Whether the device policy lets the user turn one feature on, in <see cref="RexDevicePolicy.Features"/>.</summary>
/// <param name="Allowed">Whether the user may turn it on.</param>
/// <param name="Cause">Why it's off: key, untrusted or minimum_version; null when allowed. Show a value you don't know as it is.</param>
/// <param name="Key">The policy key that turned it off, such as allow_pairing.</param>
/// <param name="Reason">Why it's off, to show a person.</param>
public sealed record RexPolicyFeature(bool Allowed, string? Cause, string? Key, string? Reason);
