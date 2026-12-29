using System.Text.Json.Serialization.Metadata;
using Devlead.Rex.Client.Api.Protocol;

namespace Devlead.Rex.Client.Api;

public sealed partial class RexApiRexClient
{
    public Task<int> GetApiRevisionAsync(CancellationToken cancellationToken) => Task.FromResult(api.ServerApiRevision);

    public async Task SendInputAsync(string blockId, IReadOnlyList<RexInput> parts, CancellationToken cancellationToken)
    {
        RexTerminalSupport.CheckInput(parts, api.ServerApiRevision, api.Revision);
        var session = await GetSessionAsync(blockId, cancellationToken);
        var request = TerminalInputRequest.From(session, blockId, parts);
        await (UsesBlockMethod
            ? api.CallAsync(
                BlockMethod<TerminalInputResponse, TerminalInputRequest.InputArgs>(
                    session, blockId, TerminalInputRequest.BlockMethodName, request.Args, RexJsonContext.Default.InputArgs),
                cancellationToken)
            : api.CallAsync(request, cancellationToken));
    }

    public async Task<string> CaptureAsync(string blockId, RexCapture? capture, CancellationToken cancellationToken)
    {
        capture ??= new RexCapture();
        RexTerminalSupport.CheckCapture(capture, api.ServerApiRevision, api.Revision);
        var session = await GetSessionAsync(blockId, cancellationToken);
        var request = TerminalFormatRequest.From(session, blockId, capture);
        var first = await (UsesBlockMethod
            ? api.CallAsync(
                BlockMethod<TerminalFormatResponse, TerminalFormatRequest.FormatArgs>(
                    session, blockId, TerminalFormatRequest.BlockMethodName, request.Args, RexJsonContext.Default.FormatArgs),
                cancellationToken)
            : api.CallAsync(request, cancellationToken));
        return await RexTerminalSupport.ReadAllAsync(
            first,
            (id, offset, token) =>
            {
                var read = new TerminalBlobReadRequest(session, blockId, new(id, offset, TerminalFormatRequest.MaxBytes));
                return UsesBlockMethod
                    ? api.CallAsync(
                        BlockMethod<TerminalBlobReadResponse, TerminalBlobReadRequest.BlobArgs>(
                            session, blockId, TerminalBlobReadRequest.BlockMethodName, read.Args, RexJsonContext.Default.BlobArgs),
                        token)
                    : api.CallAsync(read, token);
            },
            cancellationToken);
    }

    public async Task<JsonElement> CallBlockMethodAsync(string blockId, string method, JsonElement? args, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(blockId);
        ArgumentException.ThrowIfNullOrWhiteSpace(method);
        RexUnsupportedException.ThrowIfUnsupported(RexApiFeature.BlockMethods, api.ServerApiRevision, api.Revision);
        var session = await GetSessionAsync(blockId, cancellationToken);
        return await api.CallAsync(new BlockMethodRequest<JsonElement>(session, blockId, method, BlockMethodArguments(args)), cancellationToken);
    }

    /// <summary>A block method's arguments, which must be an object: null sends an empty one, as rex block call does.</summary>
    internal static JsonElement BlockMethodArguments(JsonElement? args)
        => args is { ValueKind: not (JsonValueKind.Undefined or JsonValueKind.Null) } given
            ? given.ValueKind == JsonValueKind.Object
                ? given
                : throw new ArgumentException($"A block method's arguments must be a JSON object, not {given.ValueKind}.", nameof(args))
            : EmptyArguments;

    private static readonly JsonElement EmptyArguments = JsonElement.Parse("{}");

    /// <summary>
    /// From API revision 57, terminal methods go through block.method by their short names, which reach the terminal of
    /// any block that has one, such as a plugin's. Their full names work only on blocks the terminal creator made.
    /// </summary>
    private bool UsesBlockMethod => api.Supports(RexApiFeature.PluginTerminals);

    private static BlockMethodRequest<TResponse> BlockMethod<TResponse, TArgs>(
        string session, string blockId, string method, TArgs args, JsonTypeInfo<TArgs> typeInfo)
        => new(session, blockId, method, JsonSerializer.SerializeToElement(args, typeInfo));
}
