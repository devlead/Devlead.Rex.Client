namespace Devlead.Rex.Client.Forwarding;

/// <summary>
/// A forward couldn't start, or stopped because its session went away.
/// </summary>
public sealed class RexForwardException : Exception
{
    public RexForwardException()
    {
    }

    public RexForwardException(string message)
        : base(message)
    {
    }

    public RexForwardException(string message, Exception? innerException)
        : base(message, innerException)
    {
    }
}
