namespace Devlead.Rex.Client.Api;

/// <summary>
/// The connection to the Rex server couldn't be set up, or speaks a protocol revision this client doesn't know.
/// </summary>
public sealed class RexProtocolException(string message, Exception? innerException = null)
    : Exception(message, innerException);
