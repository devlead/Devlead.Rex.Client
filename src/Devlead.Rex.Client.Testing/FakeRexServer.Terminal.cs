namespace Devlead.Rex.Client.Testing;

public sealed partial class FakeRexServer
{
    private readonly Dictionary<string, StringBuilder> terminals = [];
    private readonly Dictionary<long, string> blobs = [];
    private long lastBlob;

    /// <summary>
    /// The most bytes one format or blob_read reply holds, whatever the request asked for, so tests can make a capture
    /// come in parts. Null serves what the request asks for.
    /// </summary>
    public int? ReplyBytes { get; set; }

    /// <summary>Sets the text a pane shows, which format returns.</summary>
    public void SetTerminalText(string blockId, string text)
    {
        lock (gate)
        {
            Find(blockId);
            terminals[blockId] = new StringBuilder(text);
        }
    }

    /// <summary>
    /// The text a pane shows: what <see cref="SetTerminalText"/> set, then what input added. Text and pastes are added as
    /// they are, Enter as a newline, and other keys as their names in angle brackets.
    /// </summary>
    public string TerminalText(string blockId)
    {
        lock (gate)
        {
            return terminals.TryGetValue(blockId, out var text) ? text.ToString() : string.Empty;
        }
    }

    private JsonElement? TerminalInput(TerminalInputRequest request, bool fullName = true)
    {
        RequireRevision(TerminalInputRequest.MethodName, RexApiFeature.TerminalInput.Revision);
        CheckSession(request.SessionId);
        CheckTerminal(request.BlockId, TerminalInputRequest.MethodName, fullName);

        var text = Terminal(request.BlockId);
        var before = Encoding.UTF8.GetByteCount(text.ToString());
        foreach (var part in request.Args.Parts)
        {
            text.Append(part switch
            {
                { Text: { } value, Paste: null, Key: null } => value,
                { Paste: { } value, Text: null, Key: null } => value,
                { Key: "enter", Text: null, Paste: null } => "\n",
                { Key: { } key, Text: null, Paste: null } => $"<{key}>",
                _ => throw FakeRexException.BadRequest("Each part needs exactly one of text, paste or key."),
            });
        }

        return Write(new TerminalInputResponse(Encoding.UTF8.GetByteCount(text.ToString()) - before), RexJsonContext.Default.TerminalInputResponse);
    }

    private JsonElement? TerminalFormat(TerminalFormatRequest request, bool fullName = true)
    {
        CheckSession(request.SessionId);
        CheckTerminal(request.BlockId, TerminalFormatRequest.MethodName, fullName);

        // A server before revision 41 ignores area, as it ignores any field it doesn't know.
        var text = Terminal(request.BlockId).ToString();
        var limit = Limit(request.Args.MaxBytes);
        var (part, rest) = Split(text, 0, limit);

        long? id = null;
        if (rest > 0)
        {
            id = ++lastBlob;
            blobs[id.Value] = text;
        }

        var sized = request.Args.MaxBytes is > 0;
        return Write(
            new TerminalFormatResponse(part, id, sized ? Encoding.UTF8.GetByteCount(text) : null, sized ? rest == 0 : null),
            RexJsonContext.Default.TerminalFormatResponse);
    }

    private JsonElement? TerminalBlobRead(TerminalBlobReadRequest request, bool fullName = true)
    {
        CheckSession(request.SessionId);
        CheckTerminal(request.BlockId, TerminalBlobReadRequest.MethodName, fullName);

        if (!blobs.TryGetValue(request.Args.Id, out var text))
        {
            throw FakeRexException.NotFound("blob", request.Args.Id.ToString(CultureInfo.InvariantCulture));
        }

        var (part, rest) = Split(text, request.Args.Offset, Limit(request.Args.MaxBytes ?? 49_152));
        return Write(
            new TerminalBlobReadResponse(request.Args.Id, part, Encoding.UTF8.GetByteCount(text), rest == 0),
            RexJsonContext.Default.TerminalBlobReadResponse);
    }

    private StringBuilder Terminal(string blockId)
        => terminals.TryGetValue(blockId, out var text) ? text : terminals[blockId] = new StringBuilder();

    private long Limit(long? asked)
        => (asked is > 0 ? asked.Value : long.MaxValue, ReplyBytes) switch
        {
            (var bytes, { } most) => Math.Min(bytes, most),
            (var bytes, null) => bytes,
        };

    /// <summary>The text from byte <paramref name="offset"/> up to <paramref name="limit"/> bytes, never splitting a character.</summary>
    /// <returns>The part, and how many bytes remain after it.</returns>
    private static (string Part, long Remaining) Split(string text, long offset, long limit)
    {
        var bytes = Encoding.UTF8.GetBytes(text);
        if (offset < 0 || offset > bytes.Length)
        {
            throw FakeRexException.BadRequest($"Offset {offset} is outside the result.");
        }

        var end = (int)Math.Min(bytes.Length, offset + limit);
        while (end < bytes.Length && end > offset && (bytes[end] & 0xC0) == 0x80)
        {
            end--;
        }

        return (Encoding.UTF8.GetString(bytes, (int)offset, end - (int)offset), bytes.Length - end);
    }

    /// <summary>Answers as a server without <paramref name="method"/> does, when <see cref="ApiRevision"/> is too old for it.</summary>
    private void RequireRevision(string method, int revision)
    {
        if (ApiRevision < revision)
        {
            throw new FakeRexException("unknown_method", 404, $"Unknown method {method}");
        }
    }
}
