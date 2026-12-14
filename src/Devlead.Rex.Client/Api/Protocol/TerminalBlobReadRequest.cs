namespace Devlead.Rex.Client.Api.Protocol;

/// <summary>com.superlogical.terminal.blob_read: the next part of a result too large for one reply, such as a long capture.</summary>
public sealed record TerminalBlobReadRequest(string? SessionId, string BlockId, TerminalBlobReadRequest.BlobArgs Args)
    : IRexRequest<TerminalBlobReadResponse>
{
    public const string MethodName = "com.superlogical.terminal.blob_read";

    /// <summary>The method name without its creator's prefix, as rex block call wants it.</summary>
    public const string BlockMethodName = "blob_read";

    string IRexRequest<TerminalBlobReadResponse>.Method => MethodName;

    /// <param name="Id">The result, from the reply that named it.</param>
    /// <param name="Offset">Where to start, in bytes.</param>
    /// <param name="MaxBytes">The most bytes to return.</param>
    public sealed record BlobArgs(long Id, long Offset, long? MaxBytes);
}
