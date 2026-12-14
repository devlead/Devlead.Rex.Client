namespace Devlead.Rex.Client.Api.Protocol;

/// <summary>The answer to <see cref="TerminalFormatRequest"/>.</summary>
/// <param name="Content">The text, or its first part when <paramref name="Id"/> is set.</param>
/// <param name="Id">Set when more remains: read it with blob_read from the length of <paramref name="Content"/> in bytes.</param>
/// <param name="Total">The whole text's length in bytes.</param>
/// <param name="Eof">True when <paramref name="Content"/> is the whole text. Older servers leave it out, so check <paramref name="Id"/>.</param>
public sealed record TerminalFormatResponse(string? Content, long? Id, long? Total, bool? Eof);
