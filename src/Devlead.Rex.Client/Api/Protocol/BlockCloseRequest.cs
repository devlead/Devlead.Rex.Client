namespace Devlead.Rex.Client.Api.Protocol;

/// <summary>block.close: closes a block and ends its program.</summary>
public sealed record BlockCloseRequest(string SessionId, string BlockId) : IRexRequest<RexEmptyResponse>
{
    public const string MethodName = "block.close";

    string IRexRequest<RexEmptyResponse>.Method => MethodName;
}
