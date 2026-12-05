namespace Devlead.Rex.Client.Api.Protocol;

/// <summary>
/// com.superlogical.fs.download_begin: finds files for an fs block to send as a tar, and returns the ticket for the
/// rex.data.bytes.v1 stream that carries it.
/// </summary>
public sealed record FsDownloadBeginRequest(string SessionId, string BlockId, FsDownloadBeginRequest.DownloadArguments Args)
    : IRexRequest<FsDownloadBeginResponse>
{
    public const string MethodName = "com.superlogical.fs.download_begin";

    string IRexRequest<FsDownloadBeginResponse>.Method => MethodName;

    /// <param name="Ref">download: followed by a new UUID.</param>
    /// <param name="Paths">Files and directories, each of which may be a pattern with *, ? and [...].</param>
    /// <param name="Recursive">Whether directories are sent with everything in them. Without it a directory fails.</param>
    public sealed record DownloadArguments(string Ref, IReadOnlyList<string> Paths, bool Recursive);
}
