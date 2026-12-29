namespace Devlead.Rex.Client;

/// <summary>A key in <see cref="RexKeyAction.Keys"/>.</summary>
/// <param name="Key">The key, such as r, G, ? or ctrl+f. The case of a letter matters.</param>
/// <param name="Title">What it does, such as Show as Hex, or the action's title when the key has none of its own.</param>
/// <param name="Args">The arguments it performs the action with; null for none.</param>
public sealed record RexActionKey(string Key, string? Title, JsonElement? Args);
