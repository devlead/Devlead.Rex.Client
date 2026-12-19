namespace Devlead.Rex.Client.Api.Protocol;

/// <summary>block_creator.list: the creators the server can make blocks with, and their flavors. API revision 57.</summary>
public sealed record BlockCreatorListRequest : IRexRequest<BlockCreatorListResponse>
{
    public const string MethodName = "block_creator.list";

    string IRexRequest<BlockCreatorListResponse>.Method => MethodName;
}
