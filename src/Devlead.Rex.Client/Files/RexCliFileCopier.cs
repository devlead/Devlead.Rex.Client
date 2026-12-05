using Devlead.Rex.Client.Cli;

namespace Devlead.Rex.Client.Files;

/// <summary>
/// Copies files by running rex cp. Used when the in-process copier can't reach the server.
/// </summary>
public sealed class RexCliFileCopier(IRexCliRunner runner) : IRexFileCopier
{
    public async Task<RexCopyResult> CopyToAsync(
        IReadOnlyList<string> localPaths, string remotePath, RexCopyOptions? options = null, CancellationToken cancellationToken = default)
    {
        options ??= new RexCopyOptions();
        await runner.RunAsync([.. Command(options), .. localPaths, Remote(remotePath)], cancellationToken);
        return new RexCopyResult(null, null, null, null);
    }

    public async Task<RexCopyResult> CopyFromAsync(
        IReadOnlyList<string> remotePaths, string localPath, RexCopyOptions? options = null, CancellationToken cancellationToken = default)
    {
        options ??= new RexCopyOptions();
        await runner.RunAsync([.. Command(options), .. remotePaths.Select(Remote), localPath], cancellationToken);
        return new RexCopyResult(null, null, null, Path.GetFullPath(localPath));
    }

    private static IEnumerable<string> Command(RexCopyOptions options)
    {
        if (options.Host is { Length: > 0 } host)
        {
            yield return "-S";
            yield return host;
        }

        yield return "cp";

        if (options.Recursive)
        {
            yield return "-r";
        }

        if (options.Session is { } session)
        {
            yield return "-s";
            yield return session;
        }
    }

    // A path on the server starts with a colon. -S names the server, so the colon needs no label before it.
    private static string Remote(string path) => ":" + path;
}
