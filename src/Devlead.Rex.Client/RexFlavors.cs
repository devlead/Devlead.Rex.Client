namespace Devlead.Rex.Client;

/// <summary>
/// The full names of block flavors Rex comes with, for <see cref="RexLayout.Block"/> and
/// <see cref="IRexClient.NewBlockAsync"/>. <see cref="IRexClient.GetBlockTypesAsync"/> lists every flavor a server
/// offers, block plugins' included.
/// </summary>
public static class RexFlavors
{
    /// <summary>A terminal that runs the user's shell, or a command. <see cref="RexLayout.Terminal"/> opens one.</summary>
    public const string Shell = "com.superlogical.terminal.shell";

    /// <summary>
    /// A file browser that moves through folders with the keyboard or mouse, copies a path with y, renames files, and
    /// takes files dragged in and out. Its one option, working_dir, is the folder it opens, such as ~/src. Rex
    /// 1.1.0-preview.1 and later.
    /// </summary>
    public const string FileBrowser = "com.superlogical.fs.browser";
}
