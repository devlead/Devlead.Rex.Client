namespace Devlead.Rex.Client.Api.Protocol;

/// <summary>The answer to <see cref="OpenItemsRequest"/>.</summary>
/// <param name="BlockId">The new block that shows the items.</param>
/// <param name="Flavor">The new block's flavor, such as com.superlogical.viewer.file.</param>
/// <param name="Mime">The media type the server found for the first item, such as text/csv or inode/directory.</param>
/// <param name="Revision">The session's revision after the call.</param>
public sealed record OpenItemsResponse(string? BlockId, string Flavor, string Mime, long Revision);
