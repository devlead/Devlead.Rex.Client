namespace Devlead.Rex.Client.Cli;

/// <summary>
/// Runs the rex CLI and returns what it printed.
/// </summary>
public interface IRexCliRunner
{
    /// <returns>Standard output.</returns>
    /// <exception cref="RexCliException">rex exited with an error.</exception>
    Task<string> RunAsync(IReadOnlyList<string> args, CancellationToken cancellationToken);
}
