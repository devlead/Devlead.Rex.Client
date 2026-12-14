using Devlead.Rex.Client.Api.Protocol;

namespace Devlead.Rex.Client.Api;

/// <summary>What the API and CLI clients share for terminal input and capture: the feature checks and reading a long capture.</summary>
internal static class RexTerminalSupport
{
    /// <exception cref="RexUnsupportedException"><paramref name="revision"/> can't send input.</exception>
    public static void CheckInput(IReadOnlyList<RexInput> parts, int revision, RexApiRevision? setting = null)
    {
        ArgumentNullException.ThrowIfNull(parts);
        RexUnsupportedException.ThrowIfUnsupported(RexApiFeature.TerminalInput, revision, setting);
    }

    /// <exception cref="RexUnsupportedException"><paramref name="capture"/> sets an area and <paramref name="revision"/> can't capture one.</exception>
    public static void CheckCapture(RexCapture capture, int revision, RexApiRevision? setting = null)
    {
        if (capture.Area is not null)
        {
            RexUnsupportedException.ThrowIfUnsupported(RexApiFeature.TerminalCaptureArea, revision, setting);
        }
    }

    /// <summary>
    /// The whole text of a format reply: its content, then the rest read with blob_read when the reply says more remains.
    /// </summary>
    /// <param name="first">The format reply.</param>
    /// <param name="readAsync">Reads the result with the id from the byte offset.</param>
    /// <param name="cancellationToken">Stops reading.</param>
    /// <exception cref="RexProtocolException">blob_read returned no text before the end.</exception>
    public static async Task<string> ReadAllAsync(
        TerminalFormatResponse first,
        Func<long, long, CancellationToken, Task<TerminalBlobReadResponse>> readAsync,
        CancellationToken cancellationToken)
    {
        var content = first.Content ?? string.Empty;
        if (first.Id is not { } id || first.Eof is true)
        {
            return content;
        }

        var text = new StringBuilder(content);
        var offset = (long)Encoding.UTF8.GetByteCount(content);
        while (true)
        {
            var part = await readAsync(id, offset, cancellationToken);
            text.Append(part.Data);
            offset += Encoding.UTF8.GetByteCount(part.Data);

            if (part.Eof || offset >= part.Total)
            {
                return text.ToString();
            }

            if (part.Data.Length == 0)
            {
                throw new RexProtocolException($"Rex returned no text at byte {offset} of {part.Total} while reading a capture.");
            }
        }
    }
}
