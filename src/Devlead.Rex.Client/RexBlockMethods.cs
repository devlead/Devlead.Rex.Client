using Devlead.Rex.Client.Api.Protocol;

namespace Devlead.Rex.Client;

/// <summary>
/// The methods of the file browser and the file viewer, called through <see cref="IRexClient.CallBlockMethodAsync"/>.
/// Each returns once the block has the call, before the work is done, and the block then shows how it went. A server
/// older than the method, or a block of another flavor, answers with an error code such as method_not_found or
/// not_supported, as a <see cref="Api.RexApiException"/> or <see cref="Cli.RexCliException"/>. A block whose interface
/// isn't running yet answers conflict: without a Rex app showing it, it starts once something touches the block, such as
/// a key sent with <see cref="IRexClient.SendInputAsync"/>.
/// </summary>
public static class RexBlockMethods
{
    /// <summary>
    /// Shows a folder in the <see cref="RexFlavors.FileBrowser"/> block <paramref name="blockId"/>. If it isn't a folder,
    /// the browser stays where it is and says so. Rex 1.1.0-preview.3 and later.
    /// </summary>
    /// <param name="rex">The client.</param>
    /// <param name="blockId">The file browser.</param>
    /// <param name="path">The folder: an absolute path, one starting with ~, or one relative to the folder it shows.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    public static async Task GoToFolderAsync(this IRexClient rex, string blockId, string path, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(rex);
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        await rex.CallBlockMethodAsync(
            blockId,
            BlockMethodArgs.GoToFolder.Method,
            JsonSerializer.SerializeToElement(new BlockMethodArgs.GoToFolder(path), RexJsonContext.Default.GoToFolder),
            cancellationToken);
    }

    /// <summary>
    /// Renames a file, folder or link in the <see cref="RexFlavors.FileBrowser"/> block <paramref name="blockId"/>. It
    /// never replaces another item. Too many renames still waiting for the disk answer conflict. Rex 1.1.0-preview.3 and
    /// later.
    /// </summary>
    /// <param name="rex">The client.</param>
    /// <param name="blockId">The file browser.</param>
    /// <param name="newName">The new name: a name, not a path, so the item stays in its folder.</param>
    /// <param name="path">The item, as <see cref="GoToFolderAsync"/> takes a path; null renames the selected one.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    public static async Task RenameAsync(this IRexClient rex, string blockId, string newName, string? path, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(rex);
        ArgumentException.ThrowIfNullOrWhiteSpace(newName);
        await rex.CallBlockMethodAsync(
            blockId,
            BlockMethodArgs.Rename.Method,
            JsonSerializer.SerializeToElement(new BlockMethodArgs.Rename(newName, path), RexJsonContext.Default.Rename),
            cancellationToken);
    }

    /// <summary>
    /// Reads what's selected in the <see cref="RexFlavors.FileBrowser"/> block <paramref name="blockId"/>. It never
    /// downloads a file from cloud storage. Rex 1.1.0-preview.3 and later.
    /// </summary>
    /// <param name="rex">The client.</param>
    /// <param name="blockId">The file browser.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <returns>The selected items; empty when nothing is, as in an empty folder.</returns>
    public static async Task<IReadOnlyList<RexFileItem>> GetSelectedItemsAsync(this IRexClient rex, string blockId, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(rex);
        var result = await rex.CallBlockMethodAsync(blockId, BlockMethodArgs.Selected, null, cancellationToken);
        return [.. (result.Deserialize(RexJsonContext.Default.SelectedResponse)?.Items ?? [])
            .Where(item => item.Path is { Length: > 0 })
            .Select(item => new RexFileItem(
                item.Kind ?? "other",
                item.Name ?? Path.GetFileName(item.Path!),
                item.Path!,
                item.Mime,
                item.Size,
                item.ModifiedAt))];
    }

    /// <summary>
    /// Shows the file in the <see cref="RexFlavors.FileViewer"/> block <paramref name="blockId"/> in another view. A view
    /// that can't show the file, or a file whose type the viewer hasn't found yet, answers conflict. Rex 1.1.0-preview.4
    /// and later.
    /// </summary>
    /// <param name="rex">The client.</param>
    /// <param name="blockId">The file viewer.</param>
    /// <param name="view">The view, one of <see cref="RexViews"/>.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    public static async Task ShowViewAsync(this IRexClient rex, string blockId, string view, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(rex);
        ArgumentException.ThrowIfNullOrWhiteSpace(view);
        await rex.CallBlockMethodAsync(
            blockId,
            BlockMethodArgs.ShowView.Method,
            JsonSerializer.SerializeToElement(new BlockMethodArgs.ShowView(view), RexJsonContext.Default.ShowView),
            cancellationToken);
    }
}
