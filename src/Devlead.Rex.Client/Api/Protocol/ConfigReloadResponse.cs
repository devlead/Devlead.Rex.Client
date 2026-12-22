namespace Devlead.Rex.Client.Api.Protocol;

/// <summary>The answer to <see cref="ConfigReloadRequest"/>, and what rex config reload --json prints.</summary>
/// <param name="Generation">How many times the server has loaded the file since it started, failed loads included.</param>
/// <param name="Diagnostics">The problems in the file; null or empty when there are none.</param>
public sealed record ConfigReloadResponse(long Generation, IReadOnlyList<ConfigReloadResponse.Diagnostic>? Diagnostics = null)
{
    /// <param name="Severity">warning or error. Read a value you don't know as a warning.</param>
    /// <param name="Message">The problem in one sentence. Its wording may change.</param>
    /// <param name="Source">Where it is, as file:line, such as init.lua:22.</param>
    /// <param name="Action">The action it is about, as written.</param>
    /// <param name="Key">The key it is about, such as ctrl+a b.</param>
    /// <param name="Mode">The mode it is about.</param>
    public sealed record Diagnostic(
        string Severity,
        string Message,
        string? Source = null,
        string? Action = null,
        string? Key = null,
        string? Mode = null);
}
