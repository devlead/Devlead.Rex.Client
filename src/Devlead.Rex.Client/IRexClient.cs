namespace Devlead.Rex.Client;

/// <summary>
/// The Rex operations an app uses to build and tear down its layout.
/// </summary>
public interface IRexClient : IAsyncDisposable
{
    /// <summary>How this client reaches Rex, for logging.</summary>
    string Transport { get; }

    /// <summary>
    /// Opens a terminal running <paramref name="command"/> beside <paramref name="anchorBlock"/>,
    /// giving it <paramref name="ratioPercent"/> percent of the anchor's space. Returns the new block's ID.
    /// </summary>
    Task<string> SplitAsync(
        string anchorBlock,
        RexSplit split,
        int ratioPercent,
        string label,
        bool focus,
        string workingDirectory,
        IReadOnlyList<string> command,
        CancellationToken cancellationToken);

    /// <summary>
    /// Opens a whole <paramref name="layout"/> of terminals and nested splits beside <paramref name="anchorBlock"/> in
    /// one call, giving it <paramref name="ratio"/> (between 0 and 1) of the anchor's space.
    /// </summary>
    /// <remarks>
    /// Rex evens out the ratios inside <paramref name="layout"/> shortly after it splits into a window that already has
    /// panes, so set them again with <see cref="ResizeAsync"/> if they matter. <see cref="NewWindowAsync"/> keeps them.
    /// </remarks>
    Task<RexSplitResult> SplitAsync(
        string anchorBlock,
        RexSplit split,
        double ratio,
        RexLayout layout,
        bool focus,
        CancellationToken cancellationToken);

    /// <summary>
    /// Opens one block beside <paramref name="anchorBlock"/>, giving it <paramref name="ratio"/> (between 0 and 1) of the
    /// anchor's space, and runs it on <paramref name="host"/> when given. Returns the new block's ID.
    /// </summary>
    /// <param name="anchorBlock">The block to split.</param>
    /// <param name="split">Which side of the anchor the block goes.</param>
    /// <param name="ratio">The new block's share of the anchor's space.</param>
    /// <param name="block">A <see cref="RexLayout.Terminal"/> or a <see cref="RexLayout.Block"/>; not a split.</param>
    /// <param name="host">
    /// Null to run the block on the session's own server, or one of that server's hosts, by its label in rex hosts or its
    /// ID (host:&lt;uuid&gt;). The block runs there and still appears in this session, as with rex split --host.
    /// The host must offer the block's flavor. Needs <see cref="Api.RexApiFeature.RemoteBlocks"/>.
    /// </param>
    /// <param name="focus">Whether to focus the new block.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <exception cref="ArgumentException"><paramref name="block"/> is a split, or the server has no such host.</exception>
    /// <exception cref="Api.RexUnsupportedException"><paramref name="host"/> is given and the server can't run blocks on other hosts.</exception>
    Task<string> NewBlockAsync(
        string anchorBlock,
        RexSplit split,
        double ratio,
        RexLayout block,
        string? host,
        bool focus,
        CancellationToken cancellationToken);

    /// <summary>
    /// Moves the border between two blocks so <paramref name="beforeBlock"/> (left or top) gets <paramref name="ratio"/> of their split.
    /// </summary>
    Task ResizeAsync(string beforeBlock, string afterBlock, RexDirection direction, double ratio, CancellationToken cancellationToken);

    /// <summary>Sets the title Rex shows for a block.</summary>
    Task SetBlockLabelAsync(string blockId, string label, CancellationToken cancellationToken);

    /// <summary>Lists the blocks in the same tab as <paramref name="blockId"/>, including it.</summary>
    Task<IReadOnlyList<RexBlock>> GetWindowBlocksAsync(string blockId, CancellationToken cancellationToken);

    /// <summary>
    /// Reads the layout of the tab that holds <paramref name="blockId"/>: its splits with their ratios, where each pane
    /// sits, and which block has focus or is zoomed. Null when no tab holds the block.
    /// </summary>
    Task<RexWindowLayout?> GetWindowLayoutAsync(string blockId, CancellationToken cancellationToken);

    /// <summary>
    /// Focuses a block, which also makes its tab the one Rex shows. Focusing another block in a zoomed tab ends the zoom.
    /// </summary>
    Task FocusBlockAsync(string blockId, CancellationToken cancellationToken);

    /// <summary>
    /// Makes a block fill its tab (<paramref name="zoom"/> true), puts it back (false), or toggles (null).
    /// Returns whether it is zoomed now.
    /// </summary>
    Task<bool> ZoomBlockAsync(string blockId, bool? zoom, CancellationToken cancellationToken);

    /// <summary>Swaps the places of two blocks.</summary>
    Task SwapBlocksAsync(string blockId, string otherBlockId, CancellationToken cancellationToken);

    /// <summary>
    /// Opens a new tab named <paramref name="label"/> with <paramref name="layout"/>, in the session that holds
    /// <paramref name="sessionBlock"/>. <paramref name="focus"/> makes it the tab Rex shows.
    /// </summary>
    Task<RexWindowResult> NewWindowAsync(string sessionBlock, string label, RexLayout layout, bool focus, CancellationToken cancellationToken);

    /// <summary>Sets the title of the tab that holds <paramref name="blockId"/>.</summary>
    Task SetWindowLabelAsync(string blockId, string label, CancellationToken cancellationToken);

    /// <summary>Closes a block. Failures are logged, not thrown, so cleanup can carry on.</summary>
    Task CloseBlockAsync(string blockId, CancellationToken cancellationToken);

    /// <summary>
    /// Closes the tab that holds <paramref name="blockId"/>, with every block in it. Failures are logged, not thrown,
    /// so cleanup can carry on.
    /// </summary>
    Task CloseWindowAsync(string blockId, CancellationToken cancellationToken);

    /// <summary>
    /// The Rex server's version, API revisions, process, sessions, listeners and Tailscale state, as rex server status
    /// shows them. Every revision supports it.
    /// </summary>
    Task<RexServerStatus> GetServerStatusAsync(CancellationToken cancellationToken);

    /// <summary>
    /// The kinds of block the server can make, Rex's own and block plugins', as rex block types lists them. Needs
    /// <see cref="Api.RexApiFeature.BlockTypes"/>.
    /// </summary>
    /// <exception cref="Api.RexUnsupportedException">The server is older than Rex 1.1.0-preview.1.</exception>
    Task<IReadOnlyList<RexBlockType>> GetBlockTypesAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Restarts one of the server's block plugins, by its name in <see cref="RexServerStatus.Plugins"/>. Its blocks stay
    /// in their panes and come back when it runs again. Only works on the server's own machine. Needs
    /// <see cref="Api.RexApiFeature.PluginRestart"/>.
    /// </summary>
    /// <exception cref="Api.RexUnsupportedException">The server is older than Rex 1.1.0-preview.1.</exception>
    Task RestartPluginAsync(string name, CancellationToken cancellationToken);

    /// <summary>
    /// Opens files or folders in a new block beside <paramref name="openerBlock"/>, as Enter in the file browser does.
    /// The server picks the block by the first item's type, as the open.handlers setting in init.lua says, unless
    /// <see cref="RexOpenOptions.With"/> names one; <see cref="RexBlockType.Opens"/> lists what each block type takes.
    /// The new block gets focus. Needs <see cref="Api.RexApiFeature.OpenItems"/>.
    /// </summary>
    /// <param name="openerBlock">The block whose pane is split for the new block.</param>
    /// <param name="paths">The files or folders, on the server's machine. Relative paths are made absolute here.</param>
    /// <param name="options">Which item comes first, which flavor opens them, and on which side; null for the defaults.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <exception cref="ArgumentException">No paths, an index outside them, or a side other than right or below.</exception>
    /// <exception cref="Api.RexUnsupportedException">The server is older than Rex 1.1.0-preview.2.</exception>
    Task<RexOpenResult> OpenItemsAsync(
        string openerBlock,
        IReadOnlyList<string> paths,
        RexOpenOptions? options,
        CancellationToken cancellationToken);

    /// <summary>
    /// Makes the server read its configuration file, usually init.lua, again, as rex config reload does, and restart the
    /// block plugins it declares, Lua blocks included. A mistake in the file doesn't fail the call: the server keeps what
    /// last loaded, and <see cref="RexConfigReload.Diagnostics"/> says what is wrong. Only works on the server's own
    /// machine. Every revision supports it.
    /// </summary>
    Task<RexConfigReload> ReloadConfigAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Reads the keymap as the server resolves it for a client that sends no bindings of its own, as rex keymap --json
    /// prints it: the configuration file's bindings, block-type bindings included, and every action the server offers,
    /// with the keys that perform each block action.
    /// </summary>
    Task<RexKeymap> GetKeymapAsync(CancellationToken cancellationToken);

    /// <summary>
    /// The Rex API revision this client's calls use: the one its connection settled on, or the server's for the CLI.
    /// Compare it with <see cref="Api.RexApiFeature.Revision"/>, or use <see cref="SupportsAsync"/>.
    /// </summary>
    Task<int> GetApiRevisionAsync(CancellationToken cancellationToken);

    /// <summary>Whether <paramref name="feature"/> works through this client, so a caller can pick another way first.</summary>
    async Task<bool> SupportsAsync(Api.RexApiFeature feature, CancellationToken cancellationToken)
        => await GetApiRevisionAsync(cancellationToken) >= feature.Revision;

    /// <summary>
    /// Sends <paramref name="parts"/> to the terminal <paramref name="blockId"/> in one write, as if typed: text, pastes
    /// and keys. <see cref="RexInput.Submit"/> pastes a command and presses Enter.
    /// </summary>
    /// <exception cref="Api.RexUnsupportedException">
    /// The revision is older than <see cref="Api.RexApiFeature.TerminalInput"/> needs. Nothing was sent.
    /// </exception>
    Task SendInputAsync(string blockId, IReadOnlyList<RexInput> parts, CancellationToken cancellationToken);

    /// <summary>
    /// Reads the text of the terminal <paramref name="blockId"/>: its scrollback and live screen, or the part
    /// <see cref="RexCapture.Area"/> names. Null <paramref name="capture"/> trims line ends and reads everything.
    /// </summary>
    /// <exception cref="Api.RexUnsupportedException">
    /// <see cref="RexCapture.Area"/> is set and the revision is older than <see cref="Api.RexApiFeature.TerminalCaptureArea"/>
    /// needs. Nothing was sent.
    /// </exception>
    Task<string> CaptureAsync(string blockId, RexCapture? capture, CancellationToken cancellationToken);

    /// <summary>
    /// Calls the method <paramref name="method"/> of the block <paramref name="blockId"/>, as rex block call does, and
    /// returns its result. <see cref="RexBlockMethods"/> wraps the file browser's and viewer's methods.
    /// </summary>
    /// <param name="blockId">The block to call it on.</param>
    /// <param name="method">
    /// The method's short name, such as rename or format. Rex help.all and rex block inspect list each block's methods.
    /// </param>
    /// <param name="args">The method's own arguments, a JSON object; null sends an empty one.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <returns>The method's result as JSON: an empty object for a method without one.</returns>
    /// <exception cref="Api.RexUnsupportedException">
    /// The revision is older than <see cref="Api.RexApiFeature.BlockMethods"/> needs. Nothing was sent.
    /// </exception>
    Task<JsonElement> CallBlockMethodAsync(string blockId, string method, JsonElement? args, CancellationToken cancellationToken);
}
