namespace Devlead.Rex.Client.Files;

/// <summary>
/// Copies in-process when the server can be reached, and through the rex CLI otherwise, as rex cp itself would.
/// </summary>
public sealed partial class RexFileCopier(
    RexApiFileCopier api,
    RexCliFileCopier cli,
    ILogger<RexFileCopier> logger) : IRexFileCopier
{
    public async Task<RexCopyResult> CopyToAsync(
        IReadOnlyList<string> localPaths, string remotePath, RexCopyOptions? options = null, CancellationToken cancellationToken = default)
    {
        if (options?.ForceCli is not true)
        {
            try
            {
                return await api.CopyToAsync(localPaths, remotePath, options, cancellationToken);
            }
            catch (RexUnreachableException ex)
            {
                LogApiUnavailable(ex.InnerException!);
            }
        }

        return await cli.CopyToAsync(localPaths, remotePath, options, cancellationToken);
    }

    public async Task<RexCopyResult> CopyFromAsync(
        IReadOnlyList<string> remotePaths, string localPath, RexCopyOptions? options = null, CancellationToken cancellationToken = default)
    {
        if (options?.ForceCli is not true)
        {
            try
            {
                return await api.CopyFromAsync(remotePaths, localPath, options, cancellationToken);
            }
            catch (RexUnreachableException ex)
            {
                LogApiUnavailable(ex.InnerException!);
            }
        }

        return await cli.CopyFromAsync(remotePaths, localPath, options, cancellationToken);
    }

    [LoggerMessage(Level = LogLevel.Debug, Message = "Rex API unavailable for the copy, using rex cp")]
    private partial void LogApiUnavailable(Exception exception);
}
