using System.Text.Json.Serialization.Metadata;
using Devlead.Rex.Client.Api.Protocol;

namespace Devlead.Rex.Client.Cli;

/// <summary>
/// Talks to the Rex server through the rex CLI. Used when the in-process API client can't connect.
/// </summary>
/// <remarks>
/// Methods without a dedicated command go through rex api call, with the same request records the API client sends.
/// The session comes from -s, which accepts a block ID, so the records leave out session_id.
/// </remarks>
public sealed partial class RexCliClient(IRexCliRunner runner, ILogger<RexCliClient> logger) : IRexClient, IDisposable
{
    public string Transport => "rex CLI";

    // The DI container disposes singletons synchronously, so a sync Dispose is needed alongside DisposeAsync.
    public void Dispose()
    {
    }

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    private async Task<T> RunJsonAsync<T>(IReadOnlyList<string> args, JsonTypeInfo<T> typeInfo, CancellationToken cancellationToken)
    {
        var output = await runner.RunAsync(args, cancellationToken);
        return JsonSerializer.Deserialize(output, typeInfo)
            ?? throw new RexCliException(args, 0, $"printed no JSON: {output}");
    }

    private Task<string> CallApiAsync<TResponse>(string sessionBlock, IRexRequest<TResponse> request, CancellationToken cancellationToken)
        => runner.RunAsync(
            [
                "api", "call", "-s", sessionBlock, request.Method,
                JsonSerializer.Serialize(request, RexJsonContext.Default.GetTypeInfo(request.GetType())!),
            ],
            cancellationToken);

    private async Task<TResponse> CallApiJsonAsync<TResponse>(string sessionBlock, IRexRequest<TResponse> request, CancellationToken cancellationToken)
    {
        var output = await CallApiAsync(sessionBlock, request, cancellationToken);
        return JsonSerializer.Deserialize(output, (JsonTypeInfo<TResponse>)RexJsonContext.Default.GetTypeInfo(typeof(TResponse))!)
            ?? throw new RexCliException(["api", "call", request.Method], 0, $"printed no JSON: {output}");
    }
}
