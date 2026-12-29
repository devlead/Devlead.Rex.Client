namespace Devlead.Rex.Client.Testing;

/// <remarks>
/// What Rex 1.1.0-preview.2 (API revision 64) added: the file viewer, and session.open_items, which opens files in the
/// block whose open claims their type. The fake finds a type by extension only, and with no side it opens on the right,
/// as it has no pixels to measure.
/// </remarks>
public sealed partial class FakeRexServer
{
    private const string ViewerCreator = "com.superlogical.viewer";

    private static readonly Dictionary<string, string> MediaTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        [".csv"] = "text/csv",
        [".tsv"] = "text/tab-separated-values",
        [".txt"] = "text/plain",
        [".md"] = "text/markdown",
        [".json"] = "application/json",
        [".zip"] = "application/zip",
        [".png"] = "image/png",
        [".jpg"] = "image/jpeg",
    };

    private readonly List<RexOpenedItems> openedItems = [];

    /// <summary>What session.open_items opened, in order.</summary>
    public IReadOnlyList<RexOpenedItems> OpenedItems
    {
        get
        {
            lock (gate)
            {
                return [.. openedItems];
            }
        }
    }

    /// <summary>The media type the fake gives a path: by its extension, or inode/directory for a path ending in a slash.</summary>
    public static string MediaTypeOf(string path)
        => path.EndsWith('/') || path.EndsWith('\\')
            ? "inode/directory"
            : MediaTypes.GetValueOrDefault(Path.GetExtension(path), "application/octet-stream");

    /// <summary>The file viewer, which opens anything, but only when no other block claims the type.</summary>
    private static BlockCreatorListResponse.Creator Viewer()
    {
        var creator = Creator(ViewerCreator, "Viewer", (RexFlavors.FileViewer, "File viewer", true));
        return creator with
        {
            Flavors = [creator.Flavors![0] with { Open = [new(["*/*"], "fallback", true)] }],
            Api = Keys(("x", "toggle_hex", "Toggle Hex"), ("R", "reload", "Reload File"), ("?", "shortcuts", "Keyboard Shortcuts")),
        };
    }

    /// <summary>
    /// block_creator.list as a server on <see cref="ApiRevision"/> lists it: before 64, no viewer and no open; before 69,
    /// no default keys.
    /// </summary>
    private BlockCreatorListResponse.Creator[] ListedCreators()
        => [.. creators
            .Where(creator => ApiRevision >= RexApiFeature.OpenItems.Revision || creator.Name != ViewerCreator)
            .Select(creator => ApiRevision >= RexApiFeature.OpenItems.Revision
                ? creator
                : creator with { Flavors = [.. (creator.Flavors ?? []).Select(flavor => flavor with { Open = null })] })
            .Select(creator => ApiRevision >= KeysRevision ? creator : creator with { Api = null })];

    /// <summary>The revision that added default keys to block_creator.list: Rex 1.1.0-preview.4.</summary>
    private const int KeysRevision = 69;

    private JsonElement? OpenItems(OpenItemsRequest request)
    {
        RequireRevision(OpenItemsRequest.MethodName, RexApiFeature.OpenItems.Revision);
        CheckSession(request.SessionId);
        var index = request.Index ?? 0;
        if (request.Items is [] || index < 0 || index >= request.Items.Count)
        {
            throw FakeRexException.BadRequest("items must hold the item at index");
        }

        var item = request.Items[index];
        if (!Path.IsPathFullyQualified(item.Path))
        {
            throw FakeRexException.BadRequest($"item {index}: the path \"{item.Path}\" is not absolute");
        }

        var mime = item.Kind == OpenItemsRequest.Directory ? "inode/directory" : MediaTypeOf(item.Path);
        var flavor = request.With is { } with
            ? OpenerOf(with)
            : FlavorFor(mime) ?? throw new FakeRexException("not_supported", 400, $"nothing opens {mime}");

        var window = request.Opener is { } opener
            ? WindowHolding(opener)
            : FindWindow(activeWindowId ?? throw new FakeRexException("conflict", 409, "the session has no windows"));
        var anchor = request.Opener ?? window.FocusedBlockId!;
        var block = OpenBlock(flavor[(flavor.LastIndexOf('.') + 1)..], flavor, OptionsFor(flavor, item.Path), window.WindowId, null);

        var leaf = new FakeRexWindow.Leaf(block.BlockId);
        var direction = request.Direction == "vertical" ? RexDirection.Vertical : RexDirection.Horizontal;
        window.Insert(anchor, new FakeRexWindow.Split(NewId("split", ++lastSplit), direction, 0.5, null, leaf), leaf);
        Focus(window, block.BlockId, focus: true);

        openedItems.Add(new([.. request.Items.Select(opened => opened.Path)], flavor, mime, block.BlockId));
        return Write(new OpenItemsResponse(block.BlockId, flavor, mime, openedItems.Count), RexJsonContext.Default.OpenItemsResponse);
    }

    private string OpenerOf(string flavor)
    {
        CreatorOf(flavor);
        return FlavorsThatOpen().Any(candidate => candidate.Flavor.FullName == flavor)
            ? flavor
            : throw new FakeRexException("not_supported", 400, $"blocks of flavor \"{flavor}\" do not open items");
    }

    /// <summary>The flavor whose claim fits the type best: an exact type, then type/*, then */*; default before fallback.</summary>
    private string? FlavorFor(string mime)
    {
        var family = mime[..(mime.IndexOf('/') + 1)] + "*";
        return FlavorsThatOpen()
            .SelectMany(candidate => candidate.Flavor.Open!.SelectMany(claim => (claim.Types ?? []).Select(type => (
                candidate.Flavor.FullName,
                Specific: type == mime ? 2 : type == family ? 1 : type == "*/*" ? 0 : -1,
                Fallback: claim.Rank == "fallback"))))
            .Where(match => match.Specific >= 0)
            .OrderByDescending(match => match.Specific)
            .ThenBy(match => match.Fallback)
            .Select(match => match.FullName)
            .FirstOrDefault();
    }

    private IEnumerable<(BlockCreatorListResponse.Creator Creator, BlockCreatorListResponse.Flavor Flavor)> FlavorsThatOpen()
        => creators
            .Where(creator => creator.Availability is null)
            .SelectMany(creator => (creator.Flavors ?? []).Select(flavor => (creator, flavor)))
            .Where(candidate => candidate.flavor.Open is { Count: > 0 });

    /// <summary>The viewer shows the path; a plugin's block gets the items through its open method, which the fake skips.</summary>
    private static JsonElement? OptionsFor(string flavor, string path)
        => flavor == RexFlavors.FileViewer
            ? JsonSerializer.SerializeToElement(new FileViewerOptions(path), RexJsonContext.Default.FileViewerOptions)
            : null;
}
