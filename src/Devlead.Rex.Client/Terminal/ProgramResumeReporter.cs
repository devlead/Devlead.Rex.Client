using System.Security.Cryptography;

namespace Devlead.Rex.Client.Terminal;

/// <summary>
/// Tells the terminal how to start the program again after a restart, with the Program Resume Protocol (OSC 7577).
/// </summary>
/// <remarks>
/// See https://www.superlogical.com/rex/docs/build/program-resume. A report is signed with the token the terminal put in
/// <c>OSC7577_TOKEN</c>, which proves it came from a program the terminal started and not from text it displayed.
/// Rex also needs a trust rule in init.lua before it resumes a command.
/// </remarks>
/// <param name="output">Where to write the sequences, or null to report nothing.</param>
/// <param name="token">The terminal's token, or null when the terminal doesn't support the protocol.</param>
/// <param name="timeProvider">The clock for the report's time, <see cref="TimeProvider.System"/> when null.</param>
public sealed class ProgramResumeReporter(TextWriter? output, string? token, TimeProvider? timeProvider = null)
{
    /// <summary>The environment variable the terminal passes the token in.</summary>
    public const string TokenVariable = "OSC7577_TOKEN";

    private const int MaxReportBytes = 2048;
    private const int MaxArguments = 64;

    private readonly string? token = string.IsNullOrEmpty(token) ? null : token;

    /// <summary>
    /// Reports to standard output, or to nowhere when it's redirected. Takes the token out of this process's environment,
    /// as the protocol asks, so the programs this one starts can't report in its place.
    /// </summary>
    public static ProgramResumeReporter ForConsole()
    {
        var token = Environment.GetEnvironmentVariable(TokenVariable);
        Environment.SetEnvironmentVariable(TokenVariable, null);
        return new(Console.IsOutputRedirected ? null : Console.Out, token);
    }

    /// <summary>Whether the terminal supports the protocol and reports are written anywhere.</summary>
    public bool IsEnabled => output is not null && token is not null;

    /// <summary>
    /// Reports the command that starts this program again. Report again whenever it changes.
    /// </summary>
    /// <param name="argv">The program, as an absolute path or a bare name found on PATH, and its arguments.</param>
    /// <param name="workingDirectory">An absolute directory to start it in. The terminal won't resume it if the directory is gone.</param>
    /// <param name="pid">The process the command brings back, if it isn't this one.</param>
    /// <returns>False when nothing was reported, because the protocol isn't available or the report is too long.</returns>
    public bool Report(IReadOnlyList<string> argv, string? workingDirectory = null, int? pid = null)
    {
        ValidateArgv(argv);

        if (workingDirectory is not null && (!Path.IsPathFullyQualified(workingDirectory) || HasControlCharacter(workingDirectory)))
        {
            throw new ArgumentException($"'{workingDirectory}' isn't an absolute directory without control characters.", nameof(workingDirectory));
        }

        var body = $"{Header(pid)}:argv={string.Join(',', argv.Select(Encode))}";
        if (workingDirectory is not null)
        {
            body += $":cwd={Encode(workingDirectory)}";
        }

        if (Send(body))
        {
            return true;
        }

        // A report the terminal can't hold is ignored, which would leave an earlier command in place.
        Clear(pid);
        return false;
    }

    /// <summary>
    /// Removes the record, so the program isn't resumed. Send it when the user ends the program,
    /// not when the terminal goes away, because that's when the record is needed.
    /// </summary>
    public bool Clear(int? pid = null) => Send($"{Header(pid)}:clear=1");

    private bool Send(string body)
    {
        if (output is null || token is null)
        {
            return false;
        }

        // A plain SHA-256 of the body, a colon and the token, as the protocol defines it. Not an HMAC.
        var mac = Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes($"{body}:{token}")));
        var sequence = $"\e]7577;{body}:mac={mac}\e\\";

        if (Encoding.UTF8.GetByteCount(sequence) > MaxReportBytes)
        {
            return false;
        }

        output.Write(sequence);
        output.Flush();
        return true;
    }

    private string Header(int? pid)
        => string.Create(
            CultureInfo.InvariantCulture,
            $"pid={pid ?? Environment.ProcessId}:time={(timeProvider ?? TimeProvider.System).GetUtcNow().ToUnixTimeSeconds()}");

    private static void ValidateArgv(IReadOnlyList<string> argv)
    {
        if (argv.Count is 0 or > MaxArguments)
        {
            throw new ArgumentException($"A resume command has 1 to {MaxArguments} arguments.", nameof(argv));
        }

        var program = argv[0];
        var isBareName = program.IndexOfAny(['\\', '/']) < 0;
        if (program.Length == 0
            || (isBareName && program.StartsWith('-'))
            || (!isBareName && !Path.IsPathFullyQualified(program)))
        {
            throw new ArgumentException($"'{program}' isn't an absolute path or a bare program name.", nameof(argv));
        }

        if (argv.FirstOrDefault(HasControlCharacter) is { } invalid)
        {
            throw new ArgumentException($"The argument '{invalid}' has a control character, which a resume command can't carry.", nameof(argv));
        }
    }

    private static bool HasControlCharacter(string text) => text.Any(char.IsControl);

    private static string Encode(string text) => Convert.ToBase64String(Encoding.UTF8.GetBytes(text));
}
