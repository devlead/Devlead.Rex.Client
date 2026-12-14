namespace Devlead.Rex.Client;

/// <summary>The state of the Rex server's built-in Tailscale, in <see cref="RexServerStatus"/>.</summary>
/// <param name="State">Such as off, needs_login or running. Show a value you don't know as it is.</param>
/// <param name="DnsName">The server's name on the tailnet, when it's on one.</param>
/// <param name="HttpsUrl">The server's HTTPS URL on the tailnet, when HTTPS is available.</param>
public sealed record RexTailscaleStatus(string State, string? DnsName, string? HttpsUrl);
