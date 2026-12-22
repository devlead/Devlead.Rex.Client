namespace Devlead.Rex.Client.Api.Protocol;

/// <summary>
/// session.open_items: opens files or folders in a new block beside another. The server picks the block by the type of
/// the item at <paramref name="Index"/>, from the flavors whose open claims it, unless <paramref name="With"/> names one.
/// API revision 64.
/// </summary>
/// <param name="SessionId">The session to open them in. Null through rex api call -s, which supplies it.</param>
/// <param name="Items">The items, from 1 to 4096.</param>
/// <param name="Index">The item to show first, whose type picks the block. Null means the first.</param>
/// <param name="Opener">The block whose pane is split for the new block. Null means the focused block.</param>
/// <param name="With">The flavor to open them with, which must list open in block_creator.list.</param>
/// <param name="Direction">horizontal puts the new block on the right, vertical below; null divides the longer side.</param>
public sealed record OpenItemsRequest(
    string? SessionId,
    IReadOnlyList<OpenItemsRequest.Item> Items,
    int? Index = null,
    string? Opener = null,
    string? With = null,
    string? Direction = null) : IRexRequest<OpenItemsResponse>
{
    public const string MethodName = "session.open_items";

    public const string File = "file";

    public const string Directory = "directory";

    string IRexRequest<OpenItemsResponse>.Method => MethodName;

    /// <param name="Kind">file or directory.</param>
    /// <param name="Path">The item's absolute path on the server's machine.</param>
    /// <param name="Name">Its file name, whose extension decides its type. Null means the last part of the path.</param>
    /// <param name="Mime">A hint at its media type, such as text/csv. The server finds the type itself.</param>
    /// <param name="Size">Its size in bytes, when known.</param>
    public sealed record Item(string Kind, string Path, string? Name = null, string? Mime = null, long? Size = null);

    /// <summary>The request for <see cref="IRexClient.OpenItemsAsync"/>.</summary>
    /// <exception cref="ArgumentException">
    /// No paths, an index outside them, or a side the server can't open on (only right and below).
    /// </exception>
    internal static OpenItemsRequest From(string? sessionId, string opener, IReadOnlyList<string> paths, RexOpenOptions? options)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(opener);
        ArgumentNullException.ThrowIfNull(paths);
        if (paths is [])
        {
            throw new ArgumentException("Give at least one file or folder to open.", nameof(paths));
        }

        options ??= new();
        if (options.Index < 0 || options.Index >= paths.Count)
        {
            throw new ArgumentException($"Index {options.Index} isn't one of the {paths.Count} paths.", nameof(options));
        }

        var direction = options.Side switch
        {
            null => null,
            RexSplit.Right => "horizontal",
            RexSplit.Below => "vertical",
            _ => throw new ArgumentException(
                $"Rex opens items on the right of or below the opener, not {options.Side.Value.ToString().ToLowerInvariant()}.",
                nameof(options)),
        };

        return new(
            sessionId,
            [.. paths.Select(ToItem)],
            options.Index == 0 ? null : options.Index,
            opener,
            string.IsNullOrWhiteSpace(options.With) ? null : options.With,
            direction);
    }

    // The server needs absolute paths, and opens only items on its own machine, which is this one.
    private static Item ToItem(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        var full = System.IO.Path.GetFullPath(path);
        return new(System.IO.Directory.Exists(full) ? Directory : File, full);
    }
}
