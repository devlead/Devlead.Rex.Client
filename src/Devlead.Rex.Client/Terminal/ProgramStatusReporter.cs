using System.Text.RegularExpressions;

namespace Devlead.Rex.Client.Terminal;

/// <summary>
/// Tells the terminal what the program is doing with the Program Status Protocol (OSC 7501).
/// Rex shows it as spinners and badges on tabs and in the session picker.
/// </summary>
/// <remarks>
/// See https://www.superlogical.com/rex/docs/build/program-status. Each report replaces its record completely,
/// so every report repeats the app name. Terminals that don't know the sequence ignore it.
/// </remarks>
public sealed partial class ProgramStatusReporter
{
    private const int MaxMessageBytes = 2048;
    private const int MaxTitleBytes = 192;
    private const int MaxIdLength = 128;

    private readonly TextWriter? output;
    private readonly string app;

    /// <param name="output">Where to write the sequences, or null to report nothing.</param>
    /// <param name="app">A stable name for the program, such as cargo, of up to 32 letters, digits and _.+- characters.</param>
    public ProgramStatusReporter(TextWriter? output, string app)
    {
        if (!AppPattern().IsMatch(app))
        {
            throw new ArgumentException($"'{app}' isn't a valid app name: use 1 to 32 letters, digits and _.+- characters.", nameof(app));
        }

        this.output = output;
        this.app = app;
    }

    /// <summary>
    /// Reports to standard output, or to nowhere when it's redirected, so the sequences don't end up in a file or pipe.
    /// </summary>
    public static ProgramStatusReporter ForConsole(string app)
        => new(Console.IsOutputRedirected ? null : Console.Out, app);

    /// <summary>Whether reports are written anywhere.</summary>
    public bool IsEnabled => output is not null;

    /// <summary>
    /// Replaces the record <paramref name="id"/> addresses, or the program's root record when it's null.
    /// </summary>
    /// <param name="state">What the program is doing.</param>
    /// <param name="message">One line saying what it's doing, waiting for or finished. Control characters become spaces and long text is cut.</param>
    /// <param name="progress">Percent done, for <see cref="ProgramState.Working"/> and <see cref="ProgramState.Blocked"/>. Null means busy without a percentage.</param>
    /// <param name="kind">What a <see cref="ProgramState.Blocked"/> program is waiting for.</param>
    /// <param name="id">A record path such as build/test, for programs that report several records.</param>
    /// <param name="title">A short label for a record that isn't the root.</param>
    public void Report(
        ProgramState state,
        string? message = null,
        int? progress = null,
        BlockedKind? kind = null,
        string? id = null,
        string? title = null)
    {
        List<string> pairs = [$"state={state.ToString().ToLowerInvariant()}"];

        if (id is not null)
        {
            pairs.Add($"id={ValidateId(id)}");
        }

        if (state == ProgramState.Blocked && kind is { } blockedKind)
        {
            pairs.Add($"kind={blockedKind.ToString().ToLowerInvariant()}");
        }

        if (state is ProgramState.Working or ProgramState.Blocked && progress is { } percent)
        {
            pairs.Add($"progress={Math.Clamp(percent, 0, 100).ToString(CultureInfo.InvariantCulture)}");
        }

        pairs.Add($"app={app}");

        if (title is not null)
        {
            pairs.Add($"title={Encode(title, MaxTitleBytes)}");
        }

        if (message is not null)
        {
            pairs.Add($"msg={Encode(message, MaxMessageBytes)}");
        }

        Write(pairs);
    }

    /// <summary>
    /// Removes the record <paramref name="id"/> addresses and every record beneath it, or all of the program's records when it's null.
    /// </summary>
    public void Clear(string? id = null)
        => Write(id is null ? ["state=clear"] : ["state=clear", $"id={ValidateId(id)}"]);

    private void Write(List<string> pairs)
    {
        if (output is null)
        {
            return;
        }

        output.Write($"\e]7501;{string.Join(':', pairs)}\e\\");
        output.Flush();
    }

    private static string ValidateId(string id)
        => id.Length <= MaxIdLength && IdPattern().IsMatch(id)
            ? id
            : throw new ArgumentException(
                $"'{id}' isn't a valid record id: use up to 8 /-separated segments of 1 to 32 letters, digits and _.+- characters.",
                nameof(id));

    /// <summary>
    /// Base64 of the text as one line: control characters, which the terminal would reject, become spaces,
    /// and the text is cut at a whole character to fit <paramref name="maxBytes"/> of UTF-8.
    /// </summary>
    private static string Encode(string text, int maxBytes)
    {
        var line = new StringBuilder(text.Length);
        var bytes = 0;

        foreach (var rune in text.EnumerateRunes())
        {
            var safe = Rune.IsControl(rune) ? new Rune(' ') : rune;
            if (bytes + safe.Utf8SequenceLength > maxBytes)
            {
                break;
            }

            bytes += safe.Utf8SequenceLength;
            line.Append(safe);
        }

        return Convert.ToBase64String(Encoding.UTF8.GetBytes(line.ToString()));
    }

    [GeneratedRegex("^[A-Za-z0-9_.+-]{1,32}$")]
    private static partial Regex AppPattern();

    [GeneratedRegex("^[A-Za-z0-9_.+-]{1,32}(/[A-Za-z0-9_.+-]{1,32}){0,7}$")]
    private static partial Regex IdPattern();
}
