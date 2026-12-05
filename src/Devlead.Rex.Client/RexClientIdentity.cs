using System.Reflection;

namespace Devlead.Rex.Client;

/// <summary>
/// The name and version a client reports in its hello. Rex shows them, so they're the app's, not this library's.
/// </summary>
internal static class RexClientIdentity
{
    private static readonly AssemblyName? App = Assembly.GetEntryAssembly()?.GetName();

    public static string Name => App?.Name ?? "Devlead.Rex.Client";

    public static string Version => App?.Version?.ToString() ?? "0.0.0";
}
