namespace Devlead.Rex.Client.Api.Protocol;

/// <summary>A terminal block's options, as rex split sends them.</summary>
/// <param name="Command">The program and its arguments.</param>
/// <param name="Shell">none runs <paramref name="Command"/> directly, without a shell. Otherwise the shell to run it in.</param>
/// <param name="Cwd">The working directory, or null for the server's default.</param>
/// <param name="Env">Variables to set, from rex split --env. The names keep their case.</param>
/// <param name="Exit">What happens when the command ends; on_completion false is rex split --keep-open.</param>
/// <param name="Interactive">Run the shell as an interactive shell, from rex split --interactive.</param>
public sealed record TerminalOptions(
    IReadOnlyList<string> Command,
    string Shell,
    string? Cwd,
    IReadOnlyDictionary<string, string>? Env = null,
    TerminalOptions.ExitOptions? Exit = null,
    bool? Interactive = null)
{
    /// <summary>Runs <see cref="Command"/> directly, without a shell.</summary>
    public const string NoShell = "none";

    /// <param name="OnCompletion">Whether the block closes when its command ends.</param>
    public sealed record ExitOptions(bool OnCompletion);
}
