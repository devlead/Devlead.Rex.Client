namespace Devlead.Rex.Client.Api.Protocol;

/// <summary>The answer to <see cref="SessionOwnBlockRequest"/>: each block and its owner after the call.</summary>
public sealed record SessionOwnBlockResponse(IReadOnlyList<SessionOwnBlockResponse.OwnedBlock>? Blocks)
{
    public sealed record OwnedBlock(string BlockId, string? Owner);
}
