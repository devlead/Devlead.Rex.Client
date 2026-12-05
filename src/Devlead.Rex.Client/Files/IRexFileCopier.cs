namespace Devlead.Rex.Client.Files;

/// <summary>
/// Copies files and directories between this machine and a Rex server, as rex cp does.
/// </summary>
/// <remarks>
/// Exactly one side is on the server. A path there is relative to the home directory unless it's absolute, and a
/// leading ~ is the home directory too. On a Windows server, /C:/data is C:\data and \data is data at the top of the
/// drive that holds the home directory. A remote source may be a pattern with *, ? and [...]. The destination follows
/// cp's rules: into it when it's a directory, otherwise one source takes its name. A directory already there is merged
/// into. Nothing appears at the destination until the whole copy has arrived.
/// </remarks>
public interface IRexFileCopier
{
    /// <summary>Copies <paramref name="localPaths"/> to <paramref name="remotePath"/> on the server.</summary>
    /// <exception cref="RexCopyException">The server refused the files, or the copy didn't finish.</exception>
    Task<RexCopyResult> CopyToAsync(
        IReadOnlyList<string> localPaths, string remotePath, RexCopyOptions? options = null, CancellationToken cancellationToken = default);

    /// <summary>Copies <paramref name="remotePaths"/> on the server to <paramref name="localPath"/>.</summary>
    /// <exception cref="RexCopyException">The server couldn't send the files, or the copy didn't finish.</exception>
    Task<RexCopyResult> CopyFromAsync(
        IReadOnlyList<string> remotePaths, string localPath, RexCopyOptions? options = null, CancellationToken cancellationToken = default);
}
