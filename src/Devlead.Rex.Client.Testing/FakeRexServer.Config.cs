namespace Devlead.Rex.Client.Testing;

/// <remarks>server.config_reload, which every revision has.</remarks>
public sealed partial class FakeRexServer
{
    /// <summary>How many times server.config_reload has reloaded the configuration file.</summary>
    public long ConfigGeneration { get; private set; } = 1;

    /// <summary>The problems server.config_reload reports in the configuration file. Empty means none.</summary>
    public List<ConfigReloadResponse.Diagnostic> ConfigDiagnostics { get; } = [];

    private JsonElement? ConfigReload()
        => Write(new ConfigReloadResponse(++ConfigGeneration, [.. ConfigDiagnostics]), RexJsonContext.Default.ConfigReloadResponse);
}
