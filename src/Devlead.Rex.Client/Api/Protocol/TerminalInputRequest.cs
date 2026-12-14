namespace Devlead.Rex.Client.Api.Protocol;

/// <summary>com.superlogical.terminal.input: text, pastes and keys sent to a terminal in one write. API revision 41.</summary>
public sealed record TerminalInputRequest(string? SessionId, string BlockId, TerminalInputRequest.InputArgs Args)
    : IRexRequest<TerminalInputResponse>
{
    public const string MethodName = "com.superlogical.terminal.input";

    /// <summary>The method name without its creator's prefix, as rex block call wants it.</summary>
    public const string BlockMethodName = "input";

    string IRexRequest<TerminalInputResponse>.Method => MethodName;

    public static TerminalInputRequest From(string? sessionId, string blockId, IReadOnlyList<RexInput> parts)
        => new(sessionId, blockId, new([.. parts.Select(part => part switch
        {
            RexInput.Text text => new Part(Text: text.Value),
            RexInput.Paste paste => new Part(Paste: paste.Value),
            RexInput.Key key => new Part(Key: key.Name),
        })]));

    /// <param name="Parts">What to send, in order.</param>
    public sealed record InputArgs(IReadOnlyList<Part> Parts);

    /// <summary>Exactly one of text, paste or key.</summary>
    public sealed record Part(string? Text = null, string? Paste = null, string? Key = null);
}
