namespace Devlead.Rex.Client.Tests.Unit.Api.Protocol;

public class RexJsonContextTests
{
    [Test]
    public async Task Requests_Serialize_With_Snake_Case_Names_And_No_Nulls()
    {
        // Given
        object[] requests =
        [
            new TargetResolveRequest(["session"], ["block:1"]),
            new SessionAttachRequest("session:1"),
            new NewSplitRequest(
                "session:1",
                "block:1",
                RexDirection.Horizontal,
                NewSplitRequest.Before,
                0.3,
                Focus: false,
                new(new(
                    NewSplitRequest.TerminalFlavor,
                    "Info",
                    JsonSerializer.SerializeToElement(new TerminalOptions(["myapp", "info"], "none", "/work"), RexJsonContext.Default.TerminalOptions)))),
            new DisownBlockRequest("session:1", ["block:2"]),
            new ResizePaneRequest(null, RexDirection.Vertical, "block:1", "block:2", 0.1),
            new SetBlockLabelRequest(null, "block:2", "Info - hello.cs"),
            new SessionViewRequest("session:1"),
            new BlockCloseRequest("session:1", "block:2"),
        ];

        // When
        var json = requests.Select(request => JsonSerializer.Serialize(request, RexJsonContext.Default.GetTypeInfo(request.GetType())!));

        // Then
        await Verify(string.Join('\n', json));
    }

    [Test]
    public async Task Response_Without_Payload_Reads_Error()
    {
        // Given
        const string Json = """{"type":"response","id":"rt-1","error":{"code":"not_found","status":404,"message":"block not found"}}""";

        // When
        var response = JsonSerializer.Deserialize(Json, RexJsonContext.Default.Response);

        // Then
        await Verify(response);
    }

    [Test]
    public async Task Layouts_Serialize_As_Rex_Split_Sends_Them()
    {
        // Given
        var request = RexLayoutWire.NewSplit(null, "block:1", RexSplit.Above, 0.4, LayoutSamples.Panes, focus: false);

        // When
        var json = JsonSerializer.Serialize(request with { IdempotencyKey = null }, RexJsonContext.Default.NewSplitRequest);

        // Then
        await Verify(json);
    }

    [Test]
    public async Task Layout_Split_Refuses_A_Ratio_Outside_0_And_1()
    {
        // Given
        var terminal = new RexLayout.Terminal("Shell", []);

        // When
        string Describe(double ratio)
        {
            try
            {
                return new RexLayout.Split(RexDirection.Horizontal, ratio, terminal, terminal).Ratio.ToString(System.Globalization.CultureInfo.InvariantCulture);
            }
            catch (ArgumentOutOfRangeException ex)
            {
                return ex.GetType().Name;
            }
        }

        // Then
        await Assert.That(Describe(0.5)).IsEqualTo("0.5");
        await Assert.That(Describe(0)).IsEqualTo(nameof(ArgumentOutOfRangeException));
        await Assert.That(Describe(1)).IsEqualTo(nameof(ArgumentOutOfRangeException));
    }

    [Test]
    public async Task Layouts_Refuse_An_Interactive_Terminal_Without_A_Shell_And_A_Command()
    {
        // Given
        RexLayout[] layouts =
        [
            new RexLayout.Terminal("No shell", ["git", "status"], Options: new RexTerminalOptions { Interactive = true }),
            new RexLayout.Terminal("No command", [], Options: new RexTerminalOptions { Shell = "bash", Interactive = true }),
        ];

        // When
        var refused = layouts.Select(Refusal);

        // Then
        await Verify(refused);

        static string Refusal(RexLayout layout)
        {
            try
            {
                RexLayoutWire.ToNode(layout);
                return "accepted";
            }
            catch (ArgumentException ex)
            {
                return ex.Message;
            }
        }
    }

    [Test]
    public async Task Server_Status_Reads_The_Api_And_Cli_Shapes()
    {
        // Given, trimmed from server.status on revision 41 and rex server status --json on 1.0.1
        const string Api = """
            {"pid":101,"instance_id":"instance-1","host_id":"host-1","started_at":"2026-12-14T10:02:55.8101663Z","exit_empty":false,
             "session_count":2,"api_revision":41,"config":{"generation":1,"hash":""},"pairing":{"state":"off"},
             "tailscale":{"state":"running","dns_name":"rex-box.example.ts.net","tailnet_name":"example","https":{"state":"available","url":"https://rex-box.example.ts.net"}},
             "listeners":[{"endpoint":"npipe:////./pipe/rex","addresses":["pipe-rex"],"transport":"named_pipe","admission":"peer_credentials","primary":true}]}
            """;
        const string Cli = """
            {"endpoint":"unix:///run/user/1000/rex/server.sock","pid":202,"instance_id":"instance-2","host_id":"host-2",
             "started_at":"2026-12-14T08:17:09.058934788Z","rex_version":"1.0.1","api_revision":31,"exit_empty":false,"session_count":1,
             "log_path":"/home/user/.local/state/rex/server.log","tailscale":{"state":"off"},
             "listeners":[{"endpoint":"unix:///run/user/1000/rex/server.sock","transport":"unix","primary":true}],"you":{"kind":"unix_peer"}}
            """;

        // Trimmed from rex server status --json on 1.1.0-preview.1, with a plugin, a network plugin and a managed policy.
        const string Plugins = """
            {"endpoint":"npipe:////./pipe/rex","pid":303,"instance_id":"instance-3","host_id":"host-3","started_at":"2026-12-19T20:52:44.5457283Z",
             "rex_version":"1.1.0-preview.1","api_revision":57,"exit_empty":false,"session_count":1,"pairing":{"state":"off"},
             "listeners":[{"endpoint":"npipe:////./pipe/rex","transport":"named_pipe","admission":"peer_credentials","primary":true}],
             "plugins":[{"name":"notes","pid":4711,"version":"0.2.0","restarts":2,
                         "last_error":{"message":"the plugin crashed (exit status 1)","plugin_message":"bad settings","at":"2026-12-19T20:53:00Z"}},
                        {"name":"broken","availability":{"state":"unavailable","reason":"plugin_crashed","message":"the plugin crashed","retry_at":"2026-12-19T21:00:00Z"}}],
             "plugins_generation":3,
             "network_plugins":[{"network":"foo","addresses":["foo://studio"],"state":"needs_login","auth_url":"https://foo.example/login"}],
             "device_policy":{"managed":true,"managed_by":"Example Corp","remote_access":{"allowed":true},"tailscale":{"allowed":true},
                              "anonymous":{"allowed":false,"cause":"key","key":"allow_anonymous","reason":"Example Corp turned it off."},
                              "pairing":{"allowed":true},"network_plugins":{"allowed":true},"websocket_origins":{"any":true}}}
            """;

        // When
        var api = JsonSerializer.Deserialize(Api, RexJsonContext.Default.ServerStatusResponse);
        var cli = JsonSerializer.Deserialize(Cli, RexJsonContext.Default.ServerStatusResponse);
        var plugins = RexServerStatus.From(JsonSerializer.Deserialize(Plugins, RexJsonContext.Default.ServerStatusResponse)!, null);

        // Then
        await Verify(new { api, cli, plugins });
    }

    [Test]
    public async Task Open_Items_Block_Types_And_Config_Reload_Read_The_Preview_2_Shapes()
    {
        // Given, trimmed from Rex 1.1.0-preview.2 (revision 64): rex block types --json, session.open_items and server.config_reload
        const string Types = """
            {"creators":[{"name":"com.superlogical.viewer","title":"Viewer","description":"Shows files.","host_id":"host-1",
              "flavors":[{"name":"file","flavor":"com.superlogical.viewer.file","title":"File viewer","description":"Shows a file.",
                "options_schema":{"type":"object","properties":{"path":{"type":"string"}},"additionalProperties":false},
                "ui":["terminal"],"drop":["file","directory","text/plain"],"open":[{"types":["*/*"],"rank":"fallback","many":true}]}]},
             {"name":"tables","flavors":[{"flavor":"com.example.tables.grid","open":[{"types":["text/csv","text/tab-separated-values"]},{"types":["future/x"],"rank":"someday"}]}]}]}
            """;
        const string Opened = """{"block_id":"block:01a29c8d-5501-784d-9f0a-68e69c10d74c","flavor":"com.superlogical.viewer.file","mime":"text/csv","revision":2}""";
        const string Reloaded = """{"generation":3,"diagnostics":[{"severity":"error","source":"init.lua:2","message":"parse error near 'is'"}]}""";

        // When
        var types = RexBlockType.From(JsonSerializer.Deserialize(Types, RexJsonContext.Default.BlockCreatorListResponse)!);
        var opened = JsonSerializer.Deserialize(Opened, RexJsonContext.Default.OpenItemsResponse);
        var reloaded = RexConfigReload.From(JsonSerializer.Deserialize(Reloaded, RexJsonContext.Default.ConfigReloadResponse)!);
        var request = JsonSerializer.Serialize(
            new OpenItemsRequest(null, [new(OpenItemsRequest.File, "/data/report.csv")], Opener: "block:1", Direction: "vertical"),
            RexJsonContext.Default.OpenItemsRequest);

        // Then
        await Verify(new { types, opened, reloaded, reloaded.HasErrors, request });
    }

    [Test]
    public async Task Block_Types_Read_The_Default_Keys_Of_Preview_4()
    {
        // Given, trimmed from Rex 1.1.0-preview.4 (revision 69): rex block types --json. The keys sit beside the methods, in
        // the creator's api, and every flavor of the creator shares them. One key here supplies args, one names no action.
        const string Types = """
            {"creators":[{"name":"com.superlogical.viewer","title":"Viewer","host_id":"host-1",
              "flavors":[{"name":"file","flavor":"com.superlogical.viewer.file","title":"File viewer","ui":["terminal"]}],
              "api":{"methods":[{"name":"com.superlogical.viewer.toggle_hex","action":{"title":"Toggle Hex"}}],
                "keys":[{"key":"x","action":"toggle_hex","title":"Toggle Hex"},
                        {"key":"H","action":"show_view","args":{"view":"hex"},"title":"Show as Hex"},
                        {"key":"q","title":"Future"},
                        {"key":"?","action":"shortcuts","title":"Keyboard Shortcuts"}]}},
             {"name":"com.superlogical.fs","flavors":[{"flavor":"com.superlogical.fs.browser"},{"flavor":"com.superlogical.fs.fs"}],
              "api":{"keys":[{"key":"r","action":"rename","title":"Rename"}]}},
             {"name":"com.superlogical.terminal","flavors":[{"flavor":"com.superlogical.terminal.shell"}],"api":{"keys":null}}]}
            """;

        // When
        var types = RexBlockType.From(JsonSerializer.Deserialize(Types, RexJsonContext.Default.BlockCreatorListResponse)!);

        // Then
        await Verify(types.Select(type => new
        {
            type.Flavor,
            Keys = type.Keys.Select(key => new { key.Key, key.Action, key.Title, Args = key.Args?.GetRawText() }),
        }));
    }

    [Test]
    public async Task Keymap_Reads_Rex_Keymap_Json_Of_Preview_4()
    {
        // Given, trimmed from rex keymap --json on Rex 1.1.0-preview.4, with bindings, a mode and a diagnostic added in the
        // shapes help.all gives them. An action key without a title takes the action's; one without a key is skipped.
        const string Keymap = """
            {"bindings":[{"keys":["R"],"action":"com.superlogical.fs.rename","source":"init.lua:4","block_type":"com.superlogical.fs.browser"},
                         {"keys":["ctrl+a","left"],"action":"pane.resize","args":{"direction":"left"},"source":"init.lua:9","mode":"resize"},
                         {"keys":["ctrl+x"],"source":"init.lua:11"}],
             "diagnostics":[{"severity":"warning","source":"init.lua:11","message":"the binding names no action","key":"ctrl+x"}],
             "actions":[{"name":"com.superlogical.fs.rename","kind":"block","description":"Rename a file, folder or link.",
                         "args":{"type":"object","properties":{"name":{"type":"string"}},"required":["name"]},"keys":[{"key":"r","title":"Rename"}]},
                        {"name":"com.superlogical.viewer.show_view","kind":"block","title":"Show View",
                         "keys":[{"key":"H","args":{"view":"hex"},"title":"Show as Hex"},{"key":"I","args":{"view":"info"}},{"title":"No key"}]},
                        {"name":"dev_layout","kind":"lua","source":"init.lua:2"}],
             "modes":[{"name":"resize","exclusive":true,"blocked":null}],
             "config":{"path":"C:\\Users\\user\\AppData\\Roaming\\rex\\init.lua","exists":true,"generation":3,"instance_id":"instance-1","hash":"e292"}}
            """;

        // When
        var keymap = RexKeymap.From(JsonSerializer.Deserialize(Keymap, RexJsonContext.Default.ClientKeymapResponse)!);

        // Then
        await Verify(new
        {
            Bindings = keymap.Bindings.Select(binding => new { binding.Keys, binding.Action, Args = binding.Args?.GetRawText(), binding.Source, binding.Mode, binding.BlockType }),
            Actions = keymap.Actions.Select(action => new
            {
                action.Name,
                action.Kind,
                action.Title,
                action.Description,
                Keys = action.Keys.Select(key => new { key.Key, key.Title, Args = key.Args?.GetRawText() }),
            }),
            keymap.Modes,
            keymap.Diagnostics,
            keymap.ConfigPath,
            keymap.ConfigExists,
            keymap.ConfigGeneration,
        });
    }
}
