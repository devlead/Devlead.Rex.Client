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
}
