namespace Devlead.Rex.Client;

/// <summary>A cell of a terminal.</summary>
public closed record RexCell
{
    /// <summary>The cell the cursor is on.</summary>
    public sealed record Cursor : RexCell;

    /// <summary>The cell at column <paramref name="X"/> and row <paramref name="Y"/>, both from 0, counted from <paramref name="Origin"/>.</summary>
    public sealed record At(RexCellOrigin Origin, int X, int Y) : RexCell;
}
