namespace Devlead.Rex.Client;

/// <summary>A default key of a block type, in <see cref="RexBlockType.Keys"/>: pressing it in the block calls one of its methods.</summary>
/// <param name="Key">
/// The key: the character it types, such as r, G or ?, or a name, such as enter, space or pgdown. Modifiers come first,
/// as in ctrl+c, and the case of a letter matters.
/// </param>
/// <param name="Action">The short name of the block method it calls, such as rename or show_view.</param>
/// <param name="Title">What it does, such as Rename or Show as Hex.</param>
/// <param name="Args">The arguments it calls the method with, or null when it supplies none.</param>
public sealed record RexBlockKey(string Key, string Action, string Title, JsonElement? Args);
