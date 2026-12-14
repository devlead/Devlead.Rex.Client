namespace Devlead.Rex.Client.Api;

/// <summary>
/// A feature needs a newer Rex API revision than the connection uses. It's thrown before anything is sent, so nothing
/// happened; check <see cref="IRexClient.SupportsAsync"/> or <see cref="RexApiClient.Supports"/> first to pick another way.
/// </summary>
/// <param name="feature">The feature that was asked for.</param>
/// <param name="connectionRevision">The revision the connection uses.</param>
/// <param name="setting">The client's setting, when it chose the revision; null for the rex CLI.</param>
public sealed class RexUnsupportedException(RexApiFeature feature, int connectionRevision, RexApiRevision? setting = null)
    : NotSupportedException(Describe(feature, connectionRevision, setting))
{
    /// <summary>The feature that was asked for.</summary>
    public RexApiFeature Feature { get; } = feature;

    /// <summary>The revision the connection uses.</summary>
    public int ConnectionRevision { get; } = connectionRevision;

    /// <exception cref="RexUnsupportedException"><paramref name="connectionRevision"/> is too old for <paramref name="feature"/>.</exception>
    internal static void ThrowIfUnsupported(RexApiFeature feature, int connectionRevision, RexApiRevision? setting = null)
    {
        if (connectionRevision < feature.Revision)
        {
            throw new RexUnsupportedException(feature, connectionRevision, setting);
        }
    }

    private static string Describe(RexApiFeature feature, int connectionRevision, RexApiRevision? setting)
    {
        var advice = setting is not null && setting.Highest < feature.Revision
            ? $"This client is set to {setting}; allow revision {feature.Revision} with RexApiRevision.Negotiate or a higher Range maximum."
            : $"The Rex server speaks revision {connectionRevision}; update it to one that speaks {feature.Revision} or newer.";
        return $"{feature.Name} needs Rex API revision {feature.Revision} or newer, but this connection uses revision {connectionRevision}. {advice}";
    }
}
