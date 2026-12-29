namespace Devlead.Rex.Client.Api.Protocol;

/// <summary>The answer to <see cref="ClientKeymapRequest"/>, and what rex keymap --json prints.</summary>
/// <param name="Bindings">The bindings, the top of each key's stack first.</param>
/// <param name="Diagnostics">The problems found while merging them.</param>
/// <param name="Actions">The actions bindings can name; null when the server lists none.</param>
/// <param name="Modes">The modes the bindings use; null when there are none.</param>
/// <param name="Config">The configuration file the bindings come from.</param>
public sealed record ClientKeymapResponse(
    IReadOnlyList<ClientKeymapResponse.Binding>? Bindings,
    IReadOnlyList<ConfigReloadResponse.Diagnostic>? Diagnostics,
    IReadOnlyList<ClientKeymapResponse.Action>? Actions = null,
    IReadOnlyList<ClientKeymapResponse.Mode>? Modes = null,
    ClientKeymapResponse.ConfigFile? Config = null)
{
    /// <param name="Keys">The keys, one element per key of a sequence. With a block type, one key: the character it types.</param>
    /// <param name="Action">The action it runs.</param>
    /// <param name="Args">The arguments it runs it with, as written.</param>
    /// <param name="Source">Where it comes from, such as init.lua:12 or default.</param>
    /// <param name="Mode">The mode it applies in; null outside modes.</param>
    /// <param name="BlockType">The block type it applies to while one has focus, from Rex 1.1.0-preview.4; null for any.</param>
    public sealed record Binding(
        IReadOnlyList<string>? Keys,
        string? Action,
        JsonElement? Args = null,
        string? Source = null,
        string? Mode = null,
        string? BlockType = null);

    /// <param name="Name">Its full name, such as com.superlogical.fs.rename.</param>
    /// <param name="Kind">client, lua or block.</param>
    /// <param name="Title">The name to show a person.</param>
    /// <param name="Description">A sentence about what it does.</param>
    /// <param name="Category">The group it belongs to.</param>
    /// <param name="Keywords">More words to search for it by.</param>
    /// <param name="Args">A JSON Schema of its arguments.</param>
    /// <param name="Repeats">Whether holding the key runs it again.</param>
    /// <param name="Source">Where it's defined, as file:line.</param>
    /// <param name="Keys">The keys that perform a block action, from Rex 1.1.0-preview.4.</param>
    public sealed record Action(
        string? Name,
        string? Kind = null,
        string? Title = null,
        string? Description = null,
        string? Category = null,
        string? Keywords = null,
        JsonElement? Args = null,
        bool? Repeats = null,
        string? Source = null,
        IReadOnlyList<ActionKey>? Keys = null);

    /// <param name="Key">The key, such as r, G or ctrl+f.</param>
    /// <param name="Args">The arguments it performs the action with.</param>
    /// <param name="Title">What it does; null when the action's title says it.</param>
    public sealed record ActionKey(string? Key, JsonElement? Args = null, string? Title = null);

    /// <param name="Name">Its name, such as resize.</param>
    /// <param name="Exclusive">Whether keys it doesn't bind are ignored while it's active.</param>
    public sealed record Mode(string? Name, bool Exclusive = false);

    /// <param name="Path">Where the file is.</param>
    /// <param name="Exists">Whether it exists.</param>
    /// <param name="Generation">How many times the server has loaded it.</param>
    public sealed record ConfigFile(string? Path, bool Exists = false, long Generation = 0);
}
