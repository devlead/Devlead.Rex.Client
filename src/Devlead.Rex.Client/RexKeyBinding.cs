namespace Devlead.Rex.Client;

/// <summary>A key binding in <see cref="RexKeymap.Bindings"/>.</summary>
/// <param name="Keys">
/// The keys that trigger it, one per key of a sequence, such as ctrl+a then b. With a <paramref name="BlockType"/> it's
/// one key, the character it types, so G and g differ.
/// </param>
/// <param name="Action">The action it runs, such as pane.split or com.superlogical.fs.rename.</param>
/// <param name="Args">The arguments it runs the action with, as written; null for none.</param>
/// <param name="Source">Where it comes from, such as init.lua:12; null when unknown.</param>
/// <param name="Mode">The mode it applies in, such as resize; null outside modes.</param>
/// <param name="BlockType">
/// The block type it applies to while a block of that type has focus, as rex.bind sets it from Rex 1.1.0-preview.4;
/// null for any block.
/// </param>
public sealed record RexKeyBinding(
    IReadOnlyList<string> Keys,
    string Action,
    JsonElement? Args,
    string? Source,
    string? Mode,
    string? BlockType);
