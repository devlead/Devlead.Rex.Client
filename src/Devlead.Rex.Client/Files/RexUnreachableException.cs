namespace Devlead.Rex.Client.Files;

/// <summary>
/// The API copier couldn't reach the server, before anything was copied, so the rex CLI can try instead.
/// </summary>
internal sealed class RexUnreachableException(Exception innerException)
    : Exception(innerException.Message, innerException);
