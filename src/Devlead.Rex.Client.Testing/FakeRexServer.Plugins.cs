namespace Devlead.Rex.Client.Testing;

/// <remarks>
/// What Rex 1.1.0-preview.1 (API revision 57) added: block types and plugins, blocks of any flavor, blocks on other
/// hosts, and block methods by their short names.
/// </remarks>
public sealed partial class FakeRexServer
{
    private const string TerminalCreator = "com.superlogical.terminal";
    private const string TerminalUi = "terminal";

    private readonly List<BlockCreatorListResponse.Creator> creators =
    [
        Creator(TerminalCreator, "Terminal", (RexFlavors.Shell, "Shell", true)),
        Creator("com.superlogical.fs", "Files", (RexFlavors.FileBrowser, "File browser", true), (FsBlockOptions.Flavor, "Filesystem", false)) with
        {
            Api = Keys(("enter", "open_entry", "Open"), ("r", "rename", "Rename"), ("?", "shortcuts", "Keyboard Shortcuts")),
        },
        Creator(TunnelDialOptions.Creator, "Tunnel", (TunnelDialOptions.Flavor, "Dial tunnel", false), (TunnelListenOptions.Flavor, "Listen tunnel", false)),
        Viewer(),
    ];

    private readonly List<ServerStatusResponse.Plugin> plugins = [];
    private readonly List<string> restartedPlugins = [];

    /// <summary>
    /// The network plugins server.status reports, such as rex-net-foo for foo://studio. Rex 1.1.0-preview.1 and later.
    /// </summary>
    public List<ServerStatusResponse.NetworkPlugin> NetworkPlugins { get; } = [];

    /// <summary>Pairing's state, as server.status reports it from revision 57. Null leaves it out.</summary>
    public ServerStatusResponse.PairingStatus? Pairing { get; set; } = new("off");

    /// <summary>The device policy server.status reports. Null leaves it out.</summary>
    public ServerStatusResponse.Policy? DevicePolicy { get; set; }

    /// <summary>The plugins server.plugin_restart restarted, in order.</summary>
    public IReadOnlyList<string> RestartedPlugins
    {
        get
        {
            lock (gate)
            {
                return [.. restartedPlugins];
            }
        }
    }

    /// <summary>Adds a block plugin, as rex.plugin in init.lua declares one, with one flavor.</summary>
    /// <param name="name">The plugin's name, which is also its creator's.</param>
    /// <param name="flavor">Its flavor's full name, such as com.example.notes.page.</param>
    /// <param name="title">The flavor's title.</param>
    /// <param name="terminal">Whether its blocks have a terminal, which capture and input reach through block.method.</param>
    /// <param name="opens">
    /// The media types its blocks open with session.open_items, such as text/csv or image/*, at the default rank, so they
    /// win over the file viewer. Revision 64.
    /// </param>
    public void AddPlugin(string name, string flavor, string title, bool terminal = true, IReadOnlyList<string>? opens = null)
    {
        lock (gate)
        {
            var creator = Creator(name, title, (flavor, title, terminal));
            creators.Add(opens is null
                ? creator
                : creator with { Flavors = [creator.Flavors![0] with { Open = [new(opens)] }] });
            plugins.Add(new(name, Pid: 5000 + plugins.Count, Version: "1.0.0"));
        }
    }

    /// <summary>Makes a plugin unavailable, as a crash does, until server.plugin_restart restarts it.</summary>
    public void CrashPlugin(string name, string message = "the plugin crashed (exit status 1)")
    {
        lock (gate)
        {
            var availability = new BlockCreatorListResponse.Availability("unavailable", "plugin_crashed", "the plugin crashed");
            SetPlugin(name, plugin => plugin with
            {
                Availability = availability,
                Pid = null,
                LastError = new(message, At: new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero)),
            });
            SetCreator(name, creator => creator with { Availability = availability });
        }
    }

    private static BlockCreatorListResponse.Creator Creator(string name, string title, params (string Flavor, string Title, bool Terminal)[] flavors)
        => new(
            name,
            title,
            $"The {title} blocks.",
            "host-fake",
            Flavors: [.. flavors.Select(flavor => new BlockCreatorListResponse.Flavor(
                flavor.Flavor,
                flavor.Flavor[(flavor.Flavor.LastIndexOf('.') + 1)..],
                flavor.Title,
                $"A {flavor.Title}.",
                Ui: flavor.Terminal ? [TerminalUi] : null))]);

    /// <summary>Default keys, as Rex 1.1.0-preview.4 (API revision 69) lists them for its own blocks.</summary>
    private static BlockCreatorListResponse.CreatorApi Keys(params (string Key, string Action, string Title)[] keys)
        => new([.. keys.Select(key => new BlockCreatorListResponse.DefaultKey(key.Key, key.Action, key.Title))]);

    private JsonElement? BlockCreatorList()
    {
        RequireRevision(BlockCreatorListRequest.MethodName, RexApiFeature.BlockTypes.Revision);
        return Write(new BlockCreatorListResponse(ListedCreators()), RexJsonContext.Default.BlockCreatorListResponse);
    }

    private JsonElement? PluginRestart(PluginRestartRequest request)
    {
        RequireRevision(PluginRestartRequest.MethodName, RexApiFeature.PluginRestart.Revision);
        if (plugins.FindIndex(plugin => plugin.Name == request.Name) < 0)
        {
            throw new FakeRexException("plugin_not_found", 404, $"no plugin is named \"{request.Name}\"");
        }

        SetPlugin(request.Name, plugin => plugin with { Availability = null, Pid = 6000 + restartedPlugins.Count, Restarts = (plugin.Restarts ?? 0) + 1 });
        SetCreator(request.Name, creator => creator with { Availability = null });
        restartedPlugins.Add(request.Name);
        return null;
    }

    private void SetPlugin(string name, Func<ServerStatusResponse.Plugin, ServerStatusResponse.Plugin> change)
    {
        var index = plugins.FindIndex(plugin => plugin.Name == name);
        if (index < 0)
        {
            throw new ArgumentException($"No plugin is named \"{name}\".", nameof(name));
        }

        plugins[index] = change(plugins[index]);
    }

    private void SetCreator(string name, Func<BlockCreatorListResponse.Creator, BlockCreatorListResponse.Creator> change)
    {
        var index = creators.FindIndex(creator => creator.Name == name);
        creators[index] = change(creators[index]);
    }

    /// <summary>The flavor's creator, which must be able to make blocks.</summary>
    private BlockCreatorListResponse.Creator CreatorOf(string flavor)
    {
        var creator = creators.Find(creator => creator.Flavors?.Any(candidate => candidate.FullName == flavor) is true)
            ?? throw FakeRexException.NotFound("flavor", flavor);
        return creator.Availability is null
            ? creator
            : throw new FakeRexException("block_unavailable", 503, creator.Availability.Message ?? creator.Availability.Reason);
    }

    private bool HasTerminal(string flavor)
        => creators.SelectMany(creator => creator.Flavors ?? []).FirstOrDefault(candidate => candidate.FullName == flavor)?.Ui?.Contains(TerminalUi) is true;

    /// <summary>A layout block's command and working directory, when it's a terminal.</summary>
    private FakeRexBlock OpenBlock(string label, string flavor, JsonElement? options, string windowId, string? host)
    {
        CreatorOf(flavor);
        var terminal = flavor == RexFlavors.Shell ? options?.Deserialize(RexJsonContext.Default.TerminalOptions) : null;
        var block = new FakeRexBlock(
            NewId("block", ++lastBlock),
            windowId,
            label,
            terminal?.Command ?? [],
            terminal?.Cwd,
            Owned: true,
            flavor,
            host,
            terminal is null ? options?.GetRawText() : null);
        blocks.Add(block);
        return block;
    }

    /// <summary>session.new_block for any flavor but fs and tunnel blocks: a detached block, perhaps on another host.</summary>
    private JsonElement? NewDetachedBlock(SessionNewBlockRequest request)
    {
        if (request.Host is { } host)
        {
            if (ApiRevision < RexApiFeature.RemoteBlocks.Revision)
            {
                throw FakeRexException.BadRequest("unknown field \"host\"");
            }

            if (!hosts.Exists(listed => listed.Id == host))
            {
                throw FakeRexException.NotFound("host", host);
            }
        }

        var label = request.Label ?? request.Flavor[(request.Flavor.LastIndexOf('.') + 1)..];
        var block = OpenBlock(label, request.Flavor, request.Options, string.Empty, request.Host);
        return Write(new SessionNewBlockResponse(block.BlockId), RexJsonContext.Default.SessionNewBlockResponse);
    }

    private JsonElement? MoveBlock(MoveBlockRequest request)
    {
        CheckSession(request.SessionId);
        CheckRatio(request.Ratio);
        if (request.BlockId == request.AnchorBlockId)
        {
            throw FakeRexException.BadRequest("a block can't move beside itself");
        }

        var index = Find(request.BlockId);
        var window = WindowHolding(request.AnchorBlockId);
        RemoveFromLayout(request.BlockId);

        var leaf = new FakeRexWindow.Leaf(request.BlockId);
        var newIsBefore = request.Side == NewSplitRequest.Before;
        var split = new FakeRexWindow.Split(
            NewId("split", ++lastSplit), request.Direction, request.Ratio, newIsBefore ? leaf : null, newIsBefore ? null : leaf);
        window.Insert(request.AnchorBlockId, split, leaf);
        blocks[index] = blocks[index] with { WindowId = window.WindowId };

        return Write(new MoveBlockResponse(split.Id), RexJsonContext.Default.MoveBlockResponse);
    }

    /// <summary>block.method: a block method by its short name, on any block that has it.</summary>
    private JsonElement? BlockMethod(JsonElement payload)
    {
        RequireRevision(BlockMethodRequest<RexEmptyResponse>.MethodName, RexApiFeature.PluginTerminals.Revision);
        var method = payload.TryGetProperty("method", out var name) ? name.GetString() : null;
        return method switch
        {
            TerminalInputRequest.BlockMethodName => TerminalInput(Read(payload, RexJsonContext.Default.TerminalInputRequest), fullName: false),
            TerminalFormatRequest.BlockMethodName => TerminalFormat(Read(payload, RexJsonContext.Default.TerminalFormatRequest), fullName: false),
            TerminalBlobReadRequest.BlockMethodName => TerminalBlobRead(Read(payload, RexJsonContext.Default.TerminalBlobReadRequest), fullName: false),
            _ => throw new FakeRexException("method_not_found", 404, $"no block method is named \"{method}\""),
        };
    }

    /// <summary>
    /// Checks that a terminal method can reach the block: by its full name only a shell, which the terminal creator
    /// made, and by its short name any block with a terminal.
    /// </summary>
    private void CheckTerminal(string blockId, string method, bool fullName)
    {
        var block = blocks[Find(blockId)];
        if (fullName && block.Flavor != RexFlavors.Shell)
        {
            throw new FakeRexException("conflict", 409, $"{method} works only on blocks {TerminalCreator} made, not on a {block.Flavor} block");
        }

        if (!fullName && !HasTerminal(block.Flavor))
        {
            throw new FakeRexException("method_not_found", 404, $"a {block.Flavor} block has no method {method}");
        }
    }
}
