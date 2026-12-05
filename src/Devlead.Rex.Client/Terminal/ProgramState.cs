namespace Devlead.Rex.Client.Terminal;

/// <summary>
/// A program's state in the Program Status Protocol (OSC 7501).
/// </summary>
public enum ProgramState
{
    /// <summary>At rest, waiting for the user's next instruction.</summary>
    Idle,

    /// <summary>Running. The terminal drops this when the process exits or the shell prompts again.</summary>
    Working,

    /// <summary>Finished a piece of work the user hasn't looked at yet. Survives process exit.</summary>
    Done,

    /// <summary>Can't continue until the user does something. The terminal drops this when the process exits.</summary>
    Blocked,

    /// <summary>Failed and stopped. Survives process exit.</summary>
    Error,
}
