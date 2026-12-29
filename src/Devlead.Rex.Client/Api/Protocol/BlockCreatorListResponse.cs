namespace Devlead.Rex.Client.Api.Protocol;

/// <summary>The answer to <see cref="BlockCreatorListRequest"/>, and what rex block types --json prints.</summary>
/// <param name="Creators">Each creator, with its flavors.</param>
public sealed record BlockCreatorListResponse(IReadOnlyList<BlockCreatorListResponse.Creator>? Creators)
{
    /// <param name="Name">The creator's name, such as com.superlogical.fs, which prefixes its flavors and methods.</param>
    /// <param name="Title">The name to show a person.</param>
    /// <param name="Description">What its blocks do.</param>
    /// <param name="HostId">The host_id of the server whose creator it is.</param>
    /// <param name="Availability">Why it can't make blocks right now; null when it can.</param>
    /// <param name="Flavors">The kinds of block it makes.</param>
    /// <param name="Api">What its blocks provide; only its default keys are read here.</param>
    public sealed record Creator(
        string Name,
        string? Title = null,
        string? Description = null,
        string? HostId = null,
        Availability? Availability = null,
        IReadOnlyList<Flavor>? Flavors = null,
        CreatorApi? Api = null);

    /// <param name="Keys">The default keys of its blocks, which the blocks handle themselves. API revision 69.</param>
    public sealed record CreatorApi(IReadOnlyList<DefaultKey>? Keys = null);

    /// <param name="Key">The key, such as r, G, ? or ctrl+c, as the character it types or a name like enter.</param>
    /// <param name="Action">The short name of the block method it calls, such as rename.</param>
    /// <param name="Title">What it does, such as Rename.</param>
    /// <param name="Args">The arguments it calls the method with; null when it supplies none.</param>
    public sealed record DefaultKey(string? Key, string? Action, string? Title = null, JsonElement? Args = null);

    /// <param name="FullName">The full flavor name, such as com.superlogical.fs.browser; flavor on the wire.</param>
    /// <param name="Name">The flavor's short name, such as browser.</param>
    /// <param name="Title">The name to show a person.</param>
    /// <param name="Description">What the block does.</param>
    /// <param name="OptionsSchema">A JSON Schema for the options the flavor takes.</param>
    /// <param name="Ui">The views the block has, such as terminal. Empty for a block without one, such as a tunnel.</param>
    /// <param name="Drag">Whether items can be dragged out of the block.</param>
    /// <param name="Drop">What can be dropped on the block, such as file and directory.</param>
    /// <param name="Open">The types of file the block opens, for session.open_items. API revision 64.</param>
    public sealed record Flavor(
        [property: JsonPropertyName("flavor")] string FullName,
        string? Name = null,
        string? Title = null,
        string? Description = null,
        JsonElement? OptionsSchema = null,
        IReadOnlyList<string>? Ui = null,
        bool? Drag = null,
        IReadOnlyList<string>? Drop = null,
        IReadOnlyList<OpenClaim>? Open = null);

    /// <param name="Types">Media types in lower case, such as text/csv, image/* or */*. A folder is inode/directory.</param>
    /// <param name="Rank">default or fallback; null means default. Read a value you don't know as default.</param>
    /// <param name="Many">Whether the block takes several items in one request.</param>
    public sealed record OpenClaim(IReadOnlyList<string>? Types, string? Rank = null, bool? Many = null);

    /// <param name="State">starting (calls wait for it) or unavailable (calls fail with block_unavailable).</param>
    /// <param name="Reason">A short stable word, such as plugin_crashed.</param>
    /// <param name="Message">The reason as a sentence for people.</param>
    /// <param name="RetryAt">When the server will next try to bring it back.</param>
    public sealed record Availability(string State, string Reason, string? Message = null, DateTimeOffset? RetryAt = null);
}
