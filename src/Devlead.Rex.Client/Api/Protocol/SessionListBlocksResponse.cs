namespace Devlead.Rex.Client.Api.Protocol;

/// <summary>The answer to <see cref="SessionListBlocksRequest"/>.</summary>
public sealed record SessionListBlocksResponse(IReadOnlyList<SessionListBlocksResponse.SessionBlock>? Blocks)
{
    /// <param name="BlockId">The block's ID.</param>
    /// <param name="Label">The block's label.</param>
    /// <param name="CreatorName">The creator that made it, such as com.superlogical.tunnel.</param>
    /// <param name="Flavor">The flavor it was made from.</param>
    /// <param name="Placement">placed or detached.</param>
    /// <param name="Owner">The client that owns it, if any.</param>
    public sealed record SessionBlock(string BlockId, string Label, string? CreatorName, string? Flavor, string? Placement, string? Owner);
}
