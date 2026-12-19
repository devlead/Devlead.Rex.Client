namespace Devlead.Rex.Client.Api.Protocol;

/// <summary>What rex block ls --json prints.</summary>
public sealed record BlockListResponse(IReadOnlyList<BlockListResponse.ListedBlock> Blocks)
{
    /// <param name="BlockId">The block.</param>
    /// <param name="Label">Its label.</param>
    /// <param name="WindowId">The window it's in; null for a detached block.</param>
    /// <param name="Flavor">Its flavor, such as com.superlogical.terminal.shell.</param>
    /// <param name="Host">The host it runs on, as host:&lt;uuid&gt;; null when it runs on this server.</param>
    public sealed record ListedBlock(string BlockId, string? Label, string? WindowId, string? Flavor = null, string? Host = null);
}
