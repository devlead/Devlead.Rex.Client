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
                new(new(NewSplitRequest.TerminalFlavor, "Info", new(["myapp", "info"], "none", "/work")))),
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

        // When
        var api = JsonSerializer.Deserialize(Api, RexJsonContext.Default.ServerStatusResponse);
        var cli = JsonSerializer.Deserialize(Cli, RexJsonContext.Default.ServerStatusResponse);

        // Then
        await Verify(new { api, cli });
    }
}
