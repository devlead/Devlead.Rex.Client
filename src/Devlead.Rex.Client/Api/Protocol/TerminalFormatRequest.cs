namespace Devlead.Rex.Client.Api.Protocol;

/// <summary>com.superlogical.terminal.format: the terminal's text. Area needs API revision 41.</summary>
public sealed record TerminalFormatRequest(string? SessionId, string BlockId, TerminalFormatRequest.FormatArgs Args)
    : IRexRequest<TerminalFormatResponse>
{
    public const string MethodName = "com.superlogical.terminal.format";

    /// <summary>The method name without its creator's prefix, as rex block call wants it.</summary>
    public const string BlockMethodName = "format";

    /// <summary>The most bytes one reply holds; the rest is read with blob_read.</summary>
    public const long MaxBytes = 262_144;

    string IRexRequest<TerminalFormatResponse>.Method => MethodName;

    public static TerminalFormatRequest From(string? sessionId, string blockId, RexCapture capture)
        => new(sessionId, blockId, new("text", capture.Trim ? true : null, capture.Unwrap ? true : null, Wire(capture.Area), MaxBytes));

    private static FormatArea? Wire(RexCaptureArea? area) => area switch
    {
        null => null,
        RexCaptureArea.LiveScreen => new(Wire(new RexCell.At(RexCellOrigin.Active, 0, 0)), null),
        RexCaptureArea.UpToCursor => new(null, Wire(new RexCell.Cursor())),
        RexCaptureArea.Cells cells => new(cells.From is null ? null : Wire(cells.From), cells.To is null ? null : Wire(cells.To)),
    };

    private static JsonElement Wire(RexCell cell) => cell switch
    {
        RexCell.Cursor => JsonSerializer.SerializeToElement("cursor", RexJsonContext.Default.String),
        RexCell.At at => JsonSerializer.SerializeToElement(
            new CellPoint(at.Origin.ToString().ToLowerInvariant(), at.X, at.Y), RexJsonContext.Default.CellPoint),
    };

    /// <param name="Format">text, html or vt; this client asks for text.</param>
    /// <param name="Trim">Removes spaces from the end of each line.</param>
    /// <param name="Unwrap">Joins lines the terminal wrapped.</param>
    /// <param name="Area">Only part of the terminal.</param>
    /// <param name="MaxBytes">The most bytes in the reply; the rest is read with blob_read.</param>
    public sealed record FormatArgs(string Format, bool? Trim, bool? Unwrap, FormatArea? Area, long? MaxBytes);

    /// <param name="From">The first cell, "cursor" or a <see cref="CellPoint"/>. Null starts at the scrollback's first cell.</param>
    /// <param name="To">The last cell, "cursor" or a <see cref="CellPoint"/>. Null ends at the live screen's last cell.</param>
    public sealed record FormatArea(JsonElement? From, JsonElement? To);

    /// <param name="Tag">active, screen or history: where <paramref name="X"/> and <paramref name="Y"/> count from.</param>
    /// <param name="X">The column, from 0.</param>
    /// <param name="Y">The row, from 0.</param>
    public sealed record CellPoint(string Tag, int X, int Y);
}
