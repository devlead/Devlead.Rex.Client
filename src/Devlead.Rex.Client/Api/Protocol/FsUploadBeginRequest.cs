namespace Devlead.Rex.Client.Api.Protocol;

/// <summary>
/// com.superlogical.fs.upload_begin: prepares an fs block to receive a tar of files, and returns the ticket for the
/// rex.data.bytes.v1 stream that carries it.
/// </summary>
public sealed record FsUploadBeginRequest(string SessionId, string BlockId, FsUploadBeginRequest.UploadArguments Args)
    : IRexRequest<FsUploadBeginResponse>
{
    public const string MethodName = "com.superlogical.fs.upload_begin";

    string IRexRequest<FsUploadBeginResponse>.Method => MethodName;

    /// <param name="Ref">upload: followed by a new UUID.</param>
    /// <param name="Path">Where the files go, by the rules of cp. Empty means the working directory of the block.</param>
    /// <param name="Roots">How many top-level entries the tar holds.</param>
    /// <param name="Entries">How many files, directories and links it holds in all.</param>
    /// <param name="Size">How many bytes of file content it holds.</param>
    public sealed record UploadArguments(string Ref, string Path, long Roots, long Entries, long Size);
}
