namespace Devlead.Rex.Client.Testing;

/// <summary>Files or folders the fake opened for session.open_items.</summary>
/// <param name="Paths">The items' paths, in order.</param>
/// <param name="Flavor">The flavor that opened them.</param>
/// <param name="MediaType">The type the fake found for the first item.</param>
/// <param name="BlockId">The block it opened.</param>
public sealed record RexOpenedItems(IReadOnlyList<string> Paths, string Flavor, string MediaType, string BlockId);
