namespace Devlead.Rex.Client;

/// <summary>
/// What <see cref="IRexClient.CaptureAsync"/> reads from a terminal, as plain text.
/// </summary>
/// <param name="Trim">Removes spaces from the end of each line.</param>
/// <param name="Unwrap">Joins lines the terminal wrapped, so each line is one the program wrote.</param>
/// <param name="Area">
/// Only part of the terminal. Null reads the whole scrollback and live screen. Needs
/// <see cref="Api.RexApiFeature.TerminalCaptureArea"/>.
/// </param>
public sealed record RexCapture(bool Trim = true, bool Unwrap = false, RexCaptureArea? Area = null);
