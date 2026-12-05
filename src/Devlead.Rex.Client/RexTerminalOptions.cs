namespace Devlead.Rex.Client;

/// <summary>
/// How a terminal block runs its command, matching rex split's --env, --keep-open, --shell and --interactive.
/// </summary>
public sealed record RexTerminalOptions
{
    /// <summary>Variables to set for the command. The names keep their case.</summary>
    public IReadOnlyDictionary<string, string>? Environment { get; init; }

    /// <summary>Keeps the block open after the command ends, so its output stays readable.</summary>
    public bool KeepOpen { get; init; }

    /// <summary>
    /// The shell to run the command in, such as pwsh or bash. With no command it opens the shell itself. Null runs the
    /// command directly.
    /// </summary>
    public string? Shell { get; init; }

    /// <summary>Runs the command through <see cref="Shell"/> as an interactive shell. Needs both a command and a shell.</summary>
    public bool Interactive { get; init; }
}
