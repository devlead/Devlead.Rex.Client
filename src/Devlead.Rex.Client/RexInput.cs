namespace Devlead.Rex.Client;

/// <summary>
/// A part of the input <see cref="IRexClient.SendInputAsync"/> sends to a terminal. Every part goes out in one write,
/// so no other input lands between them.
/// </summary>
public closed record RexInput
{
    /// <summary>Pastes <paramref name="text"/> and presses Enter, which submits it whether or not the program uses bracketed paste.</summary>
    public static IReadOnlyList<RexInput> Submit(string text) => [new Paste(text), new Key("enter")];

    /// <summary>Text sent exactly as given. It may contain escape sequences.</summary>
    public sealed record Text(string Value) : RexInput;

    /// <summary>
    /// Text sent as a paste: wrapped in paste markers if the program turned on bracketed paste, otherwise with each
    /// newline sent as a carriage return.
    /// </summary>
    public sealed record Paste(string Value) : RexInput;

    /// <summary>
    /// A key pressed and released, written as in a key binding, such as enter, tab or ctrl+c. It's encoded for the
    /// program's keyboard modes.
    /// </summary>
    public sealed record Key(string Name) : RexInput;
}
