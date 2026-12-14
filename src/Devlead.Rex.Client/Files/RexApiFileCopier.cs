using System.Net.WebSockets;
using Devlead.Rex.Client.Api;
using Devlead.Rex.Client.Api.Data;
using Devlead.Rex.Client.Api.Protocol;

namespace Devlead.Rex.Client.Files;

/// <summary>
/// Copies files in-process, as rex cp does: through an fs block on the server, with the files as a tar on a data stream.
/// </summary>
public sealed partial class RexApiFileCopier(
    RexHostResolver hosts,
    IRexStreamConnector connector,
    ILogger<RexApiFileCopier> logger,
    RexClientOptions? options = null) : IRexFileCopier
{
    // When the server ends an upload early, the send fails first; its close follows right after.
    private static readonly TimeSpan EndAfterFailedSend = TimeSpan.FromSeconds(5);

    public async Task<RexCopyResult> CopyToAsync(
        IReadOnlyList<string> localPaths, string remotePath, RexCopyOptions? options = null, CancellationToken cancellationToken = default)
    {
        options ??= new RexCopyOptions();
        var plan = TarBuilder.Plan(localPaths, options.Recursive);
        var (endpoint, api) = await ConnectAsync(options.Host, cancellationToken);

        await using (api)
        {
            await using var block = await RexFsBlock.OpenAsync(api, options.Session, cancellationToken);
            var begin = await api.CallAsync(
                new FsUploadBeginRequest(
                    block.SessionId,
                    block.BlockId,
                    new(NewRef("upload"), remotePath, plan.Roots, plan.Entries, plan.Size)),
                cancellationToken);
            LogCopying("Uploading", plan.Entries, plan.Size, endpoint, begin.Path);

            await using var data = await RexDataConnection.OpenAsync(
                connector, endpoint, begin.Ticket, RexDataConnection.BytesSubprotocol, cancellationToken);

            // The block sends nothing, but reading as we write is how its early end, such as a policy refusal, arrives.
            var end = data.WaitForEndAsync(cancellationToken);
            try
            {
                await TarBuilder.WriteAsync(plan, new RexDataStream(data, options.Progress), cancellationToken);
                await data.CompleteInputAsync(cancellationToken);
            }
            catch (Exception ex) when (ex is WebSocketException or IOException)
            {
                // The server's end code says why, when it sent one. Without one, the send's error is all there is.
                if (await EndOrNullAsync(end, cancellationToken) is null or RexStreamEnd.Ok)
                {
                    throw new RexCopyException($"The upload to {endpoint} broke off: {ex.Message}", innerException: ex);
                }
            }

            EnsureOk(await end, "upload", endpoint);
            return new RexCopyResult(plan.Roots, plan.Entries, plan.Size, begin.Path);
        }
    }

    public async Task<RexCopyResult> CopyFromAsync(
        IReadOnlyList<string> remotePaths, string localPath, RexCopyOptions? options = null, CancellationToken cancellationToken = default)
    {
        options ??= new RexCopyOptions();
        if (remotePaths.Count == 0)
        {
            throw new ArgumentException("There's nothing to copy.", nameof(remotePaths));
        }

        var staging = TarExtractor.StagingDirectory(localPath);
        var (endpoint, api) = await ConnectAsync(options.Host, cancellationToken);

        await using (api)
        {
            await using var block = await RexFsBlock.OpenAsync(api, options.Session, cancellationToken);
            var begin = await api.CallAsync(
                new FsDownloadBeginRequest(block.SessionId, block.BlockId, new(NewRef("download"), remotePaths, options.Recursive)),
                cancellationToken);
            LogCopying("Downloading", begin.Entries, begin.Size, endpoint, localPath);

            await using var data = await RexDataConnection.OpenAsync(
                connector, endpoint, begin.Ticket, RexDataConnection.BytesSubprotocol, cancellationToken);

            // There's nothing to send, so end this side at once, as rex cp does.
            await data.CompleteInputAsync(cancellationToken);

            var stream = new RexDataStream(data, options.Progress);
            try
            {
                IReadOnlyList<string> roots;
                try
                {
                    roots = await TarExtractor.ExtractAsync(
                        stream, staging, new TarLimits(begin.Roots, begin.Entries, begin.Size), cancellationToken);
                }
                catch (RexCopyException) when (stream.ReachedEnd)
                {
                    // A tar cut short by the server ending the stream: its end code says why.
                    if (await EndOrNullAsync(data.WaitForEndAsync(cancellationToken), cancellationToken) is { } end and not RexStreamEnd.Ok)
                    {
                        EnsureOk(end, "download", endpoint);
                    }

                    throw;
                }

                EnsureOk(await data.WaitForEndAsync(cancellationToken), "download", endpoint);
                TarExtractor.Commit(staging, roots, localPath);
                return new RexCopyResult(begin.Roots, begin.Entries, begin.Size, Path.GetFullPath(localPath));
            }
            finally
            {
                TarExtractor.Clean(staging);
            }
        }
    }

    private async Task<(RexEndpoint Endpoint, RexApiClient Api)> ConnectAsync(string? host, CancellationToken cancellationToken)
    {
        try
        {
            var endpoint = await hosts.ResolveAsync(host, cancellationToken);
            var api = await RexApiClient.ConnectAsync(connector, endpoint, RexClientIdentity.Connect(options), cancellationToken);
            return (endpoint, api);
        }
        catch (RexProtocolException ex)
        {
            throw new RexUnreachableException(ex);
        }
    }

    private static void EnsureOk(RexStreamEnd end, string copy, RexEndpoint endpoint)
    {
        if (end is not RexStreamEnd.Ok)
        {
            throw new RexCopyException($"The Rex server at {endpoint} ended the {copy} with {end.Description}. Nothing was changed.", end);
        }
    }

    private static async Task<RexStreamEnd?> EndOrNullAsync(Task<RexStreamEnd> end, CancellationToken cancellationToken)
    {
        try
        {
            return await end.WaitAsync(EndAfterFailedSend, cancellationToken);
        }
        catch (TimeoutException)
        {
            return null;
        }
    }

    private static string NewRef(string kind) => string.Create(CultureInfo.InvariantCulture, $"{kind}:{Guid.NewGuid():D}");

    [LoggerMessage(Level = LogLevel.Debug, Message = "{Direction} {Entries} entries, {Size} bytes, with {Endpoint}: {Destination}")]
    private partial void LogCopying(string direction, long entries, long size, RexEndpoint endpoint, string destination);
}
