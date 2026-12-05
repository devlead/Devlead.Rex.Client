namespace Devlead.Rex.Client.Api.Protocol;

/// <summary>What rex block ls --json prints.</summary>
public sealed record BlockListResponse(IReadOnlyList<BlockListResponse.ListedBlock> Blocks)
{
    public sealed record ListedBlock(string BlockId, string? Label, string? WindowId);
}
