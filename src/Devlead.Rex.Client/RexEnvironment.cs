namespace Devlead.Rex.Client;

/// <summary>
/// Where Rex says this process runs, from the variables it sets in every terminal.
/// </summary>
/// <param name="Block">The pane this process runs in, from REX_BLOCK.</param>
/// <param name="Server">The Rex server's address, such as npipe:////./pipe/rex-S-1-... or unix:///run/user/1000/rex/server.sock, from REX_SERVER.</param>
public sealed record RexEnvironment(string? Block, string? Server)
{
    public const string BlockVariable = "REX_BLOCK";
    public const string ServerVariable = "REX_SERVER";

    /// <summary>Reads REX_BLOCK and REX_SERVER from this process's environment.</summary>
    public static RexEnvironment FromProcess()
        => new(Read(BlockVariable), Read(ServerVariable));

    private static string? Read(string variable)
        => Environment.GetEnvironmentVariable(variable) is { Length: > 0 } value ? value : null;
}
