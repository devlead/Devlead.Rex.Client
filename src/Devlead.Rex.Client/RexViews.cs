namespace Devlead.Rex.Client;

/// <summary>
/// The views of a <see cref="RexFlavors.FileViewer"/> block, for <see cref="RexBlockMethods.ShowViewAsync"/>. A view the
/// file can't be shown in answers conflict.
/// </summary>
public static class RexViews
{
    /// <summary>A picture.</summary>
    public const string Image = "image";

    /// <summary>CSV and TSV as a table.</summary>
    public const string Table = "table";

    /// <summary>JSON, indented and colored.</summary>
    public const string Json = "json";

    /// <summary>What's inside a zip or tar file.</summary>
    public const string Archive = "archive";

    /// <summary>What's inside a folder.</summary>
    public const string Folder = "folder";

    /// <summary>The file as text.</summary>
    public const string Text = "text";

    /// <summary>The file's bytes in hex.</summary>
    public const string Hex = "hex";

    /// <summary>The file's details.</summary>
    public const string Info = "info";
}
