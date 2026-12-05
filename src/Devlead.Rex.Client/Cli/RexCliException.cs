namespace Devlead.Rex.Client.Cli;

/// <summary>
/// The rex CLI exited with an error.
/// </summary>
public sealed class RexCliException(IReadOnlyList<string> args, int exitCode, string error)
    : Exception($"rex {string.Join(' ', args)} failed ({exitCode}): {error}")
{
    public IReadOnlyList<string> Args { get; } = args;

    public int ExitCode { get; } = exitCode;

    /// <summary>What rex wrote to standard error.</summary>
    public string Error { get; } = error;

    /// <summary>Whether rex said the block, window or session it was given doesn't exist.</summary>
    public bool IsNotFound => Error.Contains("\" not found", StringComparison.Ordinal);
}
