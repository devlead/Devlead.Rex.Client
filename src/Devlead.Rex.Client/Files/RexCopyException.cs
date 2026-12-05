using Devlead.Rex.Client.Api.Data;

namespace Devlead.Rex.Client.Files;

/// <summary>
/// A copy was refused or didn't finish. Unless the message says otherwise, the destination is unchanged.
/// </summary>
/// <param name="message">What went wrong.</param>
/// <param name="end">How the server ended the data stream, when it did.</param>
/// <param name="innerException">The error that caused it.</param>
public sealed class RexCopyException(string message, RexStreamEnd? end = null, Exception? innerException = null)
    : Exception(message, innerException)
{
    /// <summary>How the server ended the data stream, when it did.</summary>
    public RexStreamEnd? End { get; } = end;
}
