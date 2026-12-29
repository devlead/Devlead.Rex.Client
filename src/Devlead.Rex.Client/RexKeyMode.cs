namespace Devlead.Rex.Client;

/// <summary>A mode in <see cref="RexKeymap.Modes"/>.</summary>
/// <param name="Name">Its name, such as resize, which its bindings carry as <see cref="RexKeyBinding.Mode"/>.</param>
/// <param name="Exclusive">Whether keys the mode doesn't bind are ignored while it's active.</param>
public sealed record RexKeyMode(string Name, bool Exclusive);
