using System.Text.Json.Serialization.Metadata;

namespace Devlead.Rex.Client.Testing;

/// <remarks>
/// The file browser's and file viewer's block methods, reached through block.method by their short names: go_to,
/// rename and selected (Rex 1.1.0-preview.3), and show_view (Rex 1.1.0-preview.4). The fake gives them from
/// revision 69, the first it knows them at. And client.keymap, which every revision has.
/// </remarks>
public sealed partial class FakeRexServer
{
    private static readonly string[] ViewNames = ["image", "table", "json", "archive", "folder", "text", "hex", "info"];

    private readonly Dictionary<string, string> browserFolders = [];
    private readonly Dictionary<string, string> viewerViews = [];

    /// <summary>
    /// The configuration file's bindings client.keymap reports, after the block-type ones it puts first. It starts with
    /// one global binding and one for the file browser, as rex.bind makes them.
    /// </summary>
    public List<ClientKeymapResponse.Binding> KeyBindings { get; } =
    [
        new(["R"], "com.superlogical.fs.rename", Source: "init.lua:4", BlockType: RexFlavors.FileBrowser),
        new(["ctrl+shift+e"], "dev_layout", Source: "init.lua:2"),
    ];

    /// <summary>The folder the file browser <paramref name="blockId"/> shows, as go_to left it.</summary>
    public string BrowserFolder(string blockId)
    {
        lock (gate)
        {
            return FolderOf(blocks[Find(blockId)]);
        }
    }

    /// <summary>The view show_view last showed in the file viewer <paramref name="blockId"/>, or null before any.</summary>
    public string? ViewerView(string blockId)
    {
        lock (gate)
        {
            return viewerViews.GetValueOrDefault(blockId);
        }
    }

    /// <summary>A method of a file browser or a file viewer, by its short name; null when the block's creator has none such.</summary>
    private JsonElement? ContentBlockMethod(string? method, JsonElement payload)
    {
        var request = Read(payload, (JsonTypeInfo<BlockMethodRequest<JsonElement>>)RexJsonContext.Default.GetTypeInfo(typeof(BlockMethodRequest<JsonElement>))!);
        var block = blocks[Find(request.BlockId)];
        var args = request.Args;
        var known = block.Flavor switch
        {
            RexFlavors.FileBrowser => method is BlockMethodArgs.GoToFolder.Method or BlockMethodArgs.Rename.Method or BlockMethodArgs.Selected,
            RexFlavors.FileViewer => method is BlockMethodArgs.ShowView.Method,
            _ => false,
        };

        if (!known || ApiRevision < KeysRevision)
        {
            throw new FakeRexException("method_not_found", 404, $"a {block.Flavor} block has no method \"{method}\"");
        }

        return method switch
        {
            BlockMethodArgs.GoToFolder.Method => GoToFolder(block, Arguments(args, RexJsonContext.Default.GoToFolder)),
            BlockMethodArgs.Rename.Method => Rename(block, Arguments(args, RexJsonContext.Default.Rename)),
            BlockMethodArgs.Selected => Selected(block),
            _ => ShowView(block, Arguments(args, RexJsonContext.Default.ShowView)),
        };
    }

    private static T Arguments<T>(JsonElement args, JsonTypeInfo<T> typeInfo)
        => args.ValueKind == JsonValueKind.Object
            ? args.Deserialize(typeInfo) ?? throw FakeRexException.BadRequest("args must be an object")
            : throw FakeRexException.BadRequest("args must be an object");

    private JsonElement? GoToFolder(FakeRexBlock block, BlockMethodArgs.GoToFolder args)
    {
        // As the real browser, a path that isn't a folder leaves it where it is.
        var path = FakeRexFileSystem.Resolve(args.Path ?? throw FakeRexException.BadRequest("path is required"), FolderOf(block));
        if (FileSystem.Get(path) is { Kind: FakeRexFileKind.Directory })
        {
            browserFolders[block.BlockId] = path;
        }

        return null;
    }

    private JsonElement? Rename(FakeRexBlock block, BlockMethodArgs.Rename args)
    {
        if (string.IsNullOrEmpty(args.Name) || args.Name.Contains('/', StringComparison.Ordinal))
        {
            throw FakeRexException.BadRequest("name must be a name, not a path");
        }

        var path = args.Path is { } given
            ? FakeRexFileSystem.Resolve(given, FolderOf(block))
            : SelectedFile(block)?.Path ?? throw new FakeRexException("conflict", 409, "nothing is selected");
        FileSystem.Rename(path, args.Name);
        return null;
    }

    private JsonElement? Selected(FakeRexBlock block)
        => Write(
            new BlockMethodArgs.SelectedResponse(SelectedFile(block) is { } file
                ? [new(
                    file.Kind switch { FakeRexFileKind.Directory => "directory", FakeRexFileKind.Link => "link", _ => "file" },
                    Path.GetFileName(file.Path),
                    file.Path,
                    file.Kind == FakeRexFileKind.Directory ? "inode/directory" : MediaTypeOf(file.Path),
                    file.Kind == FakeRexFileKind.File ? Encoding.UTF8.GetByteCount(file.Content ?? string.Empty) : null,
                    file.ModifiedAt)]
                : []),
            RexJsonContext.Default.SelectedResponse);

    private JsonElement? ShowView(FakeRexBlock block, BlockMethodArgs.ShowView args)
    {
        if (!ViewNames.Contains(args.View, StringComparer.Ordinal))
        {
            throw new FakeRexException("conflict", 409, $"the view \"{args.View}\" can't show the file");
        }

        viewerViews[block.BlockId] = args.View;
        return null;
    }

    /// <summary>The folder a browser shows: where go_to left it, or the working_dir it was opened with, or home.</summary>
    private string FolderOf(FakeRexBlock block)
        => browserFolders.GetValueOrDefault(block.BlockId)
            ?? FakeRexFileSystem.Resolve(
                (block.Options is { } options ? JsonSerializer.Deserialize(options, RexJsonContext.Default.FsBlockOptions)?.WorkingDir : null) ?? "~");

    /// <summary>The browser's cursor, on the first entry of its folder by name, as the real one opens.</summary>
    private FakeRexFile? SelectedFile(FakeRexBlock block)
    {
        var folder = FolderOf(block);
        return FileSystem.Files.FirstOrDefault(file => file.Path != folder && FakeRexFileSystem.ParentOf(file.Path) == folder);
    }

    /// <summary>client.keymap without bindings of the caller's own: the block-type bindings, then the rest, and every action.</summary>
    private JsonElement? Keymap()
        => Write(
            new ClientKeymapResponse(
                [.. KeyBindings.Where(binding => binding.BlockType is not null), .. KeyBindings.Where(binding => binding.BlockType is null)],
                [.. ConfigDiagnostics],
                [.. ListedCreators().SelectMany(creator => (creator.Api?.Keys ?? [])
                    .Where(key => key.Action is not null)
                    .GroupBy(key => key.Action!, StringComparer.Ordinal)
                    .Select(group => new ClientKeymapResponse.Action(
                        $"{creator.Name}.{group.Key}",
                        "block",
                        Keys: [.. group.Select(key => new ClientKeymapResponse.ActionKey(key.Key, key.Args, key.Title))])))],
                Config: new("/home/rex/.config/rex/init.lua", true, ConfigGeneration)),
            RexJsonContext.Default.ClientKeymapResponse);
}
