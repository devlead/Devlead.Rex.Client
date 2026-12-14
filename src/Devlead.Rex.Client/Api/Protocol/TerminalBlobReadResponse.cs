namespace Devlead.Rex.Client.Api.Protocol;

/// <summary>The answer to <see cref="TerminalBlobReadRequest"/>.</summary>
/// <param name="Id">The result read.</param>
/// <param name="Data">The text from the offset on, never ending partway through a character.</param>
/// <param name="Total">The whole result's length in bytes.</param>
/// <param name="Eof">True when <paramref name="Data"/> reaches the end.</param>
public sealed record TerminalBlobReadResponse(long Id, string Data, long Total, bool Eof);
