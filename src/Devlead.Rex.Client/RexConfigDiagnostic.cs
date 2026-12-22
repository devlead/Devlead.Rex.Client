namespace Devlead.Rex.Client;

/// <summary>A problem in the configuration file.</summary>
/// <param name="Severity">warning or error, as the server says it.</param>
/// <param name="Message">The problem in one sentence, ready to show. Its wording may change, so don't parse it.</param>
/// <param name="Source">Where it is, as file:line, such as init.lua:22; null when unknown.</param>
/// <param name="Action">The action it is about, as written; null if none.</param>
/// <param name="Key">The key it is about, such as ctrl+a b; null if none.</param>
/// <param name="Mode">The mode it is about; null if none.</param>
public sealed record RexConfigDiagnostic(
    string Severity,
    string Message,
    string? Source = null,
    string? Action = null,
    string? Key = null,
    string? Mode = null)
{
    /// <summary>Whether part of the file was skipped. A severity this library doesn't know counts as a warning.</summary>
    public bool IsError => string.Equals(Severity, "error", StringComparison.OrdinalIgnoreCase);

    public override string ToString() => Source is null ? $"{Severity}: {Message}" : $"{Source}: {Severity}: {Message}";
}
