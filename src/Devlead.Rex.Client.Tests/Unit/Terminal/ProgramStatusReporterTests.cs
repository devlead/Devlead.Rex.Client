namespace Devlead.Rex.Client.Tests.Unit.Terminal;

public class ProgramStatusReporterTests
{
    [Test]
    public async Task Report_Writes_Osc_7501()
    {
        // Given
        using var output = new StringWriter();
        var reporter = new ProgramStatusReporter(output, "myapp");

        // When
        reporter.Report(ProgramState.Working, "Running Hello\nCake", progress: 150);
        reporter.Report(ProgramState.Blocked, "Sign in", kind: BlockedKind.Auth, id: "build/test", title: "Tests");
        reporter.Report(ProgramState.Done, "Hello Cake finished");
        reporter.Clear("build");
        reporter.Clear();

        // Then
        await Verify(output.ToString().Replace("\e", "<ESC>", StringComparison.Ordinal).Replace("<ESC>\\", "<ESC>\\\n", StringComparison.Ordinal));
    }

    [Test]
    public async Task Report_Cuts_A_Long_Message_At_A_Whole_Character()
    {
        // Given
        using var output = new StringWriter();
        var reporter = new ProgramStatusReporter(output, "myapp");
        var message = new string('x', 2047) + "é and more";

        // When
        reporter.Report(ProgramState.Done, message);

        // Then
        var encoded = output.ToString().Split("msg=")[1].TrimEnd('\\', '\e');
        var sent = Encoding.UTF8.GetString(Convert.FromBase64String(encoded));
        await Verify(new { Bytes = Encoding.UTF8.GetByteCount(sent), Ending = sent[^3..] });
    }

    [Test]
    public async Task Constructor_Rejects_An_Invalid_App_Name()
    {
        // Given
        const string App = "not valid";

        // When
        void Create() => _ = new ProgramStatusReporter(null, App);

        // Then
        await Throws(Create).IgnoreStackTrace();
    }
}
