namespace Devlead.Rex.Client.Api.Protocol;

/// <summary>The answer to <see cref="TerminalInputRequest"/>.</summary>
/// <param name="BytesWritten">The bytes queued once every part was encoded.</param>
public sealed record TerminalInputResponse(long BytesWritten);
