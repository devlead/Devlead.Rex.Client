namespace Devlead.Rex.Client.Api.Protocol;

/// <summary>hosts.list: the other Rex servers the user reaches by label.</summary>
public sealed record HostsListRequest : IRexRequest<HostsListResponse>
{
    public const string MethodName = "hosts.list";

    string IRexRequest<HostsListResponse>.Method => MethodName;
}
