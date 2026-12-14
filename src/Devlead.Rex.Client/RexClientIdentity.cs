using System.Reflection;
using Devlead.Rex.Client.Api;

namespace Devlead.Rex.Client;

/// <summary>
/// The name and version a client reports in its hello. Rex shows them, so they're the app's, not this library's.
/// </summary>
internal static class RexClientIdentity
{
    private static readonly AssemblyName? App = Assembly.GetEntryAssembly()?.GetName();

    public static string Name => App?.Name ?? "Devlead.Rex.Client";

    public static string Version => App?.Version?.ToString() ?? "0.0.0";

    /// <summary>The hello for this app, accepting the revisions <paramref name="options"/> sets.</summary>
    public static RexConnectOptions Connect(RexClientOptions? options, string? label = null)
        => new(Name, Version, label, Revision: options?.Revision);
}
