using System.Text.RegularExpressions;

namespace Devlead.Rex.Client.Tests;

/// <summary>
/// Replaces loopback ports, which the OS picks, so snapshots stay the same every run.
/// </summary>
public static partial class PortScrubber
{
    public static string Scrub(string line)
        => PortField().Replace(LoopbackPort().Replace(line, "127.0.0.1:{port}"), match => match.Groups["name"].Value + "{port}");

    [GeneratedRegex(@"127\.0\.0\.1:\d+")]
    private static partial Regex LoopbackPort();

    /// <summary>A port in a snapshot's field or in JSON, except 0, which asks for a free port.</summary>
    [GeneratedRegex(@"(?<name>Port: |""port"":)[1-9]\d*")]
    private static partial Regex PortField();
}
