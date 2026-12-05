namespace Devlead.Rex.Client.Api.Protocol;

/// <summary>The answer to <see cref="HostsListRequest"/>.</summary>
public sealed record HostsListResponse(IReadOnlyList<HostsListResponse.ListedHost>? Hosts)
{
    /// <param name="Label">The name the user reaches the host by.</param>
    /// <param name="Endpoints">Where the host's server answers, such as its Tailscale name.</param>
    public sealed record ListedHost(string Label, IReadOnlyList<string>? Endpoints);
}
