namespace Devlead.Rex.Client.Terminal;

/// <summary>
/// What a <see cref="ProgramState.Blocked"/> program is waiting for.
/// </summary>
public enum BlockedKind
{
    /// <summary>Approval to do something.</summary>
    Permission,

    /// <summary>An answer the user has to type.</summary>
    Question,

    /// <summary>A login, token, or credential.</summary>
    Auth,
}
