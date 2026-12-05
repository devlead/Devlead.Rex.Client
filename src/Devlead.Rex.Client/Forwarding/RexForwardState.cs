namespace Devlead.Rex.Client.Forwarding;

/// <summary>
/// Whether anyone runs a forward, as rex forward ls shows it.
/// </summary>
public enum RexForwardState
{
    /// <summary>Its owner is connected and relays connections.</summary>
    Active,

    /// <summary>Its owner's connection was lost, and the server waits for it to come back.</summary>
    Away,

    /// <summary>Its owner is gone. Running the same forward again from that machine takes the block over.</summary>
    Orphaned,
}
