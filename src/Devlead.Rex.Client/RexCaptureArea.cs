namespace Devlead.Rex.Client;

/// <summary>A part of a terminal to capture.</summary>
public closed record RexCaptureArea
{
    /// <summary>The live screen, without the scrollback above it.</summary>
    public sealed record LiveScreen : RexCaptureArea;

    /// <summary>From the start of the scrollback to the cursor.</summary>
    public sealed record UpToCursor : RexCaptureArea;

    /// <summary>
    /// From <paramref name="From"/> to <paramref name="To"/>, both included. Null for <paramref name="From"/> starts at the
    /// first cell of the scrollback, and null for <paramref name="To"/> ends at the last cell of the live screen.
    /// </summary>
    public sealed record Cells(RexCell? From, RexCell? To) : RexCaptureArea;
}
