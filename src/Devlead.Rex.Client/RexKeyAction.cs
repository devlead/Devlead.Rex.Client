namespace Devlead.Rex.Client;

/// <summary>An action in <see cref="RexKeymap.Actions"/>, which a binding can name.</summary>
/// <param name="Name">Its full name, such as com.superlogical.fs.rename. A configuration file action's has no dot.</param>
/// <param name="Kind">What performs it: client, lua or block; null when unknown.</param>
/// <param name="Title">The name to show a person, such as Rename; null when the server sends none.</param>
/// <param name="Description">A sentence about what it does.</param>
/// <param name="Category">The group it belongs to, such as Layouts.</param>
/// <param name="Keys">
/// The keys that perform a block action while a block of its type has focus: the default keys with the configuration
/// file's changes. Empty for other actions and before Rex 1.1.0-preview.4.
/// </param>
public sealed record RexKeyAction(
    string Name,
    string? Kind,
    string? Title,
    string? Description,
    string? Category,
    IReadOnlyList<RexActionKey> Keys);
