namespace Devlead.Rex.Client;

/// <summary>
/// A layout to open in one call: a terminal, or a split of two layouts with a ratio, nested as deep as needed.
/// </summary>
public abstract record RexLayout
{
    private RexLayout()
    {
    }

    /// <summary>A terminal block running <paramref name="Command"/>.</summary>
    /// <param name="Label">The title Rex shows.</param>
    /// <param name="Command">The program and its arguments. Without <see cref="RexTerminalOptions.Shell"/> it runs directly.</param>
    /// <param name="WorkingDirectory">The working directory, or null for the server's default.</param>
    /// <param name="Options">Environment, keep-open and shell options, or null for none.</param>
    public sealed record Terminal(
        string Label,
        IReadOnlyList<string> Command,
        string? WorkingDirectory = null,
        RexTerminalOptions? Options = null) : RexLayout;

    /// <summary>Two layouts beside each other.</summary>
    /// <param name="Direction">Side by side or one above the other.</param>
    /// <param name="Ratio">The before (left or top) part's share, between 0 and 1.</param>
    /// <param name="Before">The left or top part.</param>
    /// <param name="After">The right or bottom part.</param>
    public sealed record Split(RexDirection Direction, double Ratio, RexLayout Before, RexLayout After) : RexLayout
    {
        /// <summary>The before (left or top) part's share, between 0 and 1.</summary>
        public double Ratio { get; init; } = Ratio is > 0 and < 1
            ? Ratio
            : throw new ArgumentOutOfRangeException(nameof(Ratio), Ratio, "A split's ratio is between 0 and 1.");
    }
}
