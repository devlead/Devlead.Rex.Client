namespace Devlead.Rex.Client.Api;

/// <summary>
/// A feature that needs a newer Rex API revision than <see cref="RexApiRevision.Oldest"/>, and the revision it needs.
/// </summary>
/// <param name="Name">What it does, as error messages name it.</param>
/// <param name="Revision">The lowest revision it works with.</param>
/// <remarks>
/// A revision is listed only once this library was checked against a server on it, so a feature may work on a
/// slightly older server than its <paramref name="Revision"/>.
/// </remarks>
public sealed record RexApiFeature(string Name, int Revision)
{
    /// <summary>Sending text, pastes and keys to a terminal in one write, with <see cref="IRexClient.SendInputAsync"/>.</summary>
    public static RexApiFeature TerminalInput { get; } = new("Sending input to a terminal", 41);

    /// <summary>Capturing only part of a terminal, with <see cref="RexCapture.Area"/>.</summary>
    public static RexApiFeature TerminalCaptureArea { get; } = new("Capturing part of a terminal", 41);

    /// <summary>Every feature, oldest first.</summary>
    public static IReadOnlyList<RexApiFeature> All { get; } = [TerminalInput, TerminalCaptureArea];

    public override string ToString() => $"{Name} (API revision {Revision})";
}
