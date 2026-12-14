using System.Text.Json.Serialization.Metadata;
using Devlead.Rex.Client.Api;
using Devlead.Rex.Client.Api.Protocol;

namespace Devlead.Rex.Client.Cli;

public sealed partial class RexCliClient
{
    private int? apiRevision;

    /// <remarks>
    /// rex block call passes the arguments through as they are, so the server's revision is what counts. It's read
    /// from rex server status once.
    /// </remarks>
    public async Task<int> GetApiRevisionAsync(CancellationToken cancellationToken)
        => apiRevision ??= (await RunJsonAsync(["server", "status", "--json"], RexJsonContext.Default.ServerStatusResponse, cancellationToken))
            .ApiRevision ?? RexApiRevision.Oldest;

    public async Task SendInputAsync(string blockId, IReadOnlyList<RexInput> parts, CancellationToken cancellationToken)
    {
        RexTerminalSupport.CheckInput(parts, await GetApiRevisionAsync(cancellationToken));
        var request = TerminalInputRequest.From(null, blockId, parts);
        await CallBlockAsync(blockId, TerminalInputRequest.BlockMethodName, request.Args, RexJsonContext.Default.InputArgs, cancellationToken);
    }

    public async Task<string> CaptureAsync(string blockId, RexCapture? capture, CancellationToken cancellationToken)
    {
        capture ??= new RexCapture();
        RexTerminalSupport.CheckCapture(capture, await GetApiRevisionAsync(cancellationToken));
        var request = TerminalFormatRequest.From(null, blockId, capture);
        var first = Parse(
            await CallBlockAsync(blockId, TerminalFormatRequest.BlockMethodName, request.Args, RexJsonContext.Default.FormatArgs, cancellationToken),
            RexJsonContext.Default.TerminalFormatResponse);
        return await RexTerminalSupport.ReadAllAsync(
            first,
            async (id, offset, token) => Parse(
                await CallBlockAsync(
                    blockId,
                    TerminalBlobReadRequest.BlockMethodName,
                    new TerminalBlobReadRequest.BlobArgs(id, offset, TerminalFormatRequest.MaxBytes),
                    RexJsonContext.Default.BlobArgs,
                    token),
                RexJsonContext.Default.TerminalBlobReadResponse),
            cancellationToken);
    }

    private Task<string> CallBlockAsync<TArgs>(string blockId, string method, TArgs args, JsonTypeInfo<TArgs> typeInfo, CancellationToken cancellationToken)
        => runner.RunAsync(["block", "call", "-b", blockId, method, JsonSerializer.Serialize(args, typeInfo)], cancellationToken);

    private static T Parse<T>(string output, JsonTypeInfo<T> typeInfo)
        => JsonSerializer.Deserialize(output, typeInfo)
            ?? throw new RexCliException(["block", "call"], 0, $"printed no JSON: {output}");
}
