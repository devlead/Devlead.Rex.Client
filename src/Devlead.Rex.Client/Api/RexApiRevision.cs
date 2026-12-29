namespace Devlead.Rex.Client.Api;

/// <summary>
/// Which revisions of the Rex control API a client accepts. The client asks for the highest one in its hello, and the
/// server answers with the revision the connection uses, which must be one the setting accepts.
/// </summary>
/// <remarks>
/// <para>
/// A Rex server answers with the revision the client asked for, or its own if that's lower. A server on revision 57
/// talks to a client that asks for 41 at 41, and the other way round.
/// </para>
/// <para>
/// This library speaks revisions <see cref="Oldest"/> to <see cref="Latest"/>. Features that need a newer revision than
/// the connection uses throw <see cref="RexUnsupportedException"/> before sending anything; check
/// <see cref="IRexClient.SupportsAsync"/> or <see cref="RexApiClient.Supports"/> first to pick another way.
/// </para>
/// </remarks>
public closed record RexApiRevision
{
    /// <summary>The oldest revision this library speaks: Rex 1.0.1.</summary>
    public const int Oldest = 31;

    /// <summary>The newest revision this library speaks: Rex 1.1.0-preview.4.</summary>
    public const int Latest = 69;

    /// <summary>What clients use unless told otherwise: <see cref="Negotiate"/>.</summary>
    public static RexApiRevision Default { get; } = new Negotiate();

    /// <summary>The revision the hello asks for: the highest this setting accepts.</summary>
    public int Highest => this switch
    {
        Exact exact => exact.Revision,
        Range range => range.Maximum,
        Negotiate => Latest,
    };

    /// <summary>The lowest revision this setting accepts.</summary>
    public int Lowest => this switch
    {
        Exact exact => exact.Revision,
        Range range => range.Minimum,
        Negotiate => Oldest,
    };

    /// <summary>Whether a connection may use <paramref name="revision"/>.</summary>
    public bool Accepts(int revision) => revision >= Lowest && revision <= Highest;

    private static int Check(int revision, string name)
        => revision is >= Oldest and <= Latest
            ? revision
            : throw new ArgumentOutOfRangeException(
                name, revision, $"This library speaks Rex API revisions {Oldest} to {Latest}, not {revision}.");

    /// <summary>
    /// Only <paramref name="Revision"/>: the server must answer with exactly it. Use it to pin the protocol, as this
    /// library did with 31 before it could negotiate.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">The revision isn't one this library speaks.</exception>
    public sealed record Exact(int Revision) : RexApiRevision
    {
        public int Revision { get; } = Check(Revision, nameof(Revision));

        public override string ToString() => $"Exact({Revision})";
    }

    /// <summary>
    /// Any revision from <paramref name="Minimum"/> to <paramref name="Maximum"/>, asking for <paramref name="Maximum"/>.
    /// Use it to require a feature's revision while still accepting newer ones.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">
    /// A revision isn't one this library speaks, or <paramref name="Minimum"/> is above <paramref name="Maximum"/>.
    /// </exception>
    public sealed record Range(int Minimum, int Maximum) : RexApiRevision
    {
        public int Minimum { get; } = Check(Minimum, nameof(Minimum));

        public int Maximum { get; } = Check(Maximum, nameof(Maximum)) >= Minimum
            ? Maximum
            : throw new ArgumentOutOfRangeException(nameof(Maximum), Maximum, $"Maximum is below Minimum ({Minimum}).");

        public override string ToString() => $"Range({Minimum}, {Maximum})";
    }

    /// <summary>
    /// Every revision this library speaks, <see cref="Oldest"/> to <see cref="Latest"/>: the newest the server has,
    /// with the features of that revision. The default.
    /// </summary>
    public sealed record Negotiate : RexApiRevision
    {
        public override string ToString() => "Negotiate";
    }
}
