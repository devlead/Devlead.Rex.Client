namespace Devlead.Rex.Client;

/// <summary>What <see cref="IRexClient.ReloadConfigAsync"/> found in the configuration file.</summary>
/// <param name="Generation">How many times the server has loaded the file since it started, failed loads included.</param>
/// <param name="Diagnostics">The problems in the file, if any.</param>
public sealed record RexConfigReload(long Generation, IReadOnlyList<RexConfigDiagnostic> Diagnostics)
{
    /// <summary>
    /// Whether a problem stopped part of the file from loading. The server then keeps the keys, actions and hosts from
    /// the last load that worked.
    /// </summary>
    public bool HasErrors => Diagnostics.Any(diagnostic => diagnostic.IsError);

    internal static RexConfigReload From(Api.Protocol.ConfigReloadResponse response)
        => new(
            response.Generation,
            [.. (response.Diagnostics ?? []).Select(diagnostic => new RexConfigDiagnostic(
                diagnostic.Severity,
                diagnostic.Message,
                diagnostic.Source,
                diagnostic.Action,
                diagnostic.Key,
                diagnostic.Mode))]);
}
