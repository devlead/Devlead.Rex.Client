namespace Devlead.Rex.Client.Tests.Unit.Terminal;

public class ProgramResumeReporterTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 5, 12, 0, 0, TimeSpan.Zero);

    [Test]
    public async Task Report_Writes_A_Signed_Osc_7577()
    {
        // Given
        using var output = new StringWriter();
        var reporter = new ProgramResumeReporter(output, "token", new FakeTimeProvider(Now));

        // When
        var reported = reporter.Report(["myapp", "host", "--resume", "abc"], pid: 42);
        var cleared = reporter.Clear(pid: 42);

        // Then
        await Verify(new
        {
            reported,
            cleared,
            Output = output.ToString().Replace("\e", "<ESC>", StringComparison.Ordinal).Replace("<ESC>\\", "<ESC>\\\n", StringComparison.Ordinal),
        });
    }

    [Test]
    public async Task Report_Does_Nothing_Without_A_Token()
    {
        // Given
        using var output = new StringWriter();
        var reporter = new ProgramResumeReporter(output, token: null);

        // When
        var reported = reporter.Report(["myapp"]);

        // Then
        await Verify(new { reporter.IsEnabled, reported, Output = output.ToString() });
    }

    [Test]
    public async Task Report_Rejects_A_Relative_Program()
    {
        // Given
        var reporter = new ProgramResumeReporter(null, "token");

        // When
        void Report() => reporter.Report(["bin/myapp"]);

        // Then
        await Throws(Report).IgnoreStackTrace();
    }
}
