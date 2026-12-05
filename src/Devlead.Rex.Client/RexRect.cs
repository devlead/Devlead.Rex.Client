namespace Devlead.Rex.Client;

/// <summary>
/// Where a pane sits in its window, as shares of the window's width and height, from the top left.
/// </summary>
public readonly record struct RexRect(double X, double Y, double Width, double Height);
