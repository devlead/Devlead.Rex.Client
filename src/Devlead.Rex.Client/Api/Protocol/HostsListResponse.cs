namespace Devlead.Rex.Client.Api.Protocol;

/// <summary>The answer to <see cref="HostsListRequest"/>.</summary>
public sealed record HostsListResponse(IReadOnlyList<HostsListResponse.ListedHost>? Hosts)
{
    /// <param name="Label">The name the user reaches the host by.</param>
    /// <param name="Endpoints">Where the host's server answers, such as its Tailscale name.</param>
    /// <param name="Id">The host's ID, such as host:&lt;uuid&gt;, which session.new_block takes to run a block there.</param>
    /// <param name="HostId">The host_id its server reported when it was added, to tell whether a server is this host.</param>
    public sealed record ListedHost(string Label, IReadOnlyList<string>? Endpoints, string? Id = null, string? HostId = null);
}
