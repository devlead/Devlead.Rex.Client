namespace Devlead.Rex.Client;

/// <summary>Where <see cref="RexCell.At"/> counts rows from.</summary>
public enum RexCellOrigin
{
    /// <summary>The top left of the live screen.</summary>
    Active,

    /// <summary>The first row of the scrollback, continuing through the live screen.</summary>
    Screen,

    /// <summary>The first row of the scrollback, ending at the last row above the live screen.</summary>
    History,
}
