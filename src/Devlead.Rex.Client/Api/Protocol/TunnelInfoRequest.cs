namespace Devlead.Rex.Client.Api.Protocol;

/// <summary>com.superlogical.tunnel.info: what a tunnel forwards and how many connections it relays.</summary>
public sealed record TunnelInfoRequest(string SessionId, string BlockId) : IRexRequest<TunnelInfoResponse>
{
    public const string MethodName = "com.superlogical.tunnel.info";

    string IRexRequest<TunnelInfoResponse>.Method => MethodName;

    /// <summary>The method takes no arguments, which it gets as an empty object.</summary>
    public RexEmptyResponse Args { get; } = new();
}
