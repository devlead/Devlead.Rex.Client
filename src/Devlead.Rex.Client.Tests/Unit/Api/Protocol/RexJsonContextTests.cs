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
}
