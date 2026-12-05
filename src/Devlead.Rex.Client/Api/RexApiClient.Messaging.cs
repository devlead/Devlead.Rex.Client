using System.Net.WebSockets;
using System.Text.Json.Serialization.Metadata;
using Devlead.Rex.Client.Api.Protocol;

namespace Devlead.Rex.Client.Api;

public sealed partial class RexApiClient
{
    /// <summary>
    /// Calls an API method and waits for its answer.
    /// </summary>
    /// <exception cref="RexApiException">The server answered with an error.</exception>
    /// <exception cref="RexProtocolException">The connection closed before the answer came.</exception>
    public async Task<TResponse> CallAsync<TResponse>(IRexRequest<TResponse> request, CancellationToken cancellationToken)
    {
        var id = string.Create(CultureInfo.InvariantCulture, $"rt-{Interlocked.Increment(ref nextId)}");
        var completion = new TaskCompletionSource<JsonElement>(TaskCreationOptions.RunContinuationsAsynchronously);
        pending[id] = completion;

        try
        {
            var payload = JsonSerializer.SerializeToElement(request, TypeInfo(request.GetType()));
            await SendAsync(
                new RexFrame.Request(RexFrame.Request.TypeName, id, request.Method, payload),
                RexJsonContext.Default.Request,
                cancellationToken);

            using var registration = cancellationToken.Register(() => completion.TrySetCanceled(cancellationToken));
            var frame = (await completion.Task).Deserialize(RexJsonContext.Default.Response)
                ?? throw new RexProtocolException($"The Rex server sent an empty response to {request.Method}.");

            if (frame.Error is { } error)
            {
                throw new RexApiException(request.Method, error.Code ?? "unknown", error.Status, error.Message ?? string.Empty);
            }

            // A method without a result may send no payload, which reads as an empty object.
            var typeInfo = (JsonTypeInfo<TResponse>)TypeInfo(typeof(TResponse));
            return frame.Payload is { ValueKind: JsonValueKind.Object or JsonValueKind.Array } result
                ? result.Deserialize(typeInfo)!
                : JsonSerializer.Deserialize("{}", typeInfo)!;
        }
        finally
        {
            pending.TryRemove(id, out _);
        }
    }

    /// <summary>
    /// Calls <paramref name="handler"/> with every event the server sends from now on, until the result is disposed.
    /// </summary>
    /// <remarks>
    /// Handlers run on the loop that reads the connection, one event at a time, so they must return quickly: hand the
    /// event to a channel rather than call the server. A handler that throws is skipped for that event.
    /// </remarks>
    public IDisposable Subscribe(Action<RexEvent> handler)
    {
        lock (handlersGate)
        {
            handlers = [.. handlers, handler];
        }

        return new Subscription(this, handler);
    }

    private void Unsubscribe(Action<RexEvent> handler)
    {
        lock (handlersGate)
        {
            handlers = [.. handlers.Where(existing => existing != handler)];
        }
    }

    private void Dispatch(JsonDocument message)
    {
        var current = Volatile.Read(ref handlers);
        if (current.Length == 0 || RexEvent.Parse(message.RootElement) is not { } serverEvent)
        {
            return;
        }

        foreach (var handler in current)
        {
            try
            {
                handler(serverEvent);
            }
            catch (Exception)
            {
                // One handler's mistake mustn't stop the connection or the other handlers.
            }
        }
    }

    private static JsonTypeInfo TypeInfo(Type type)
        => RexJsonContext.Default.GetTypeInfo(type)
            ?? throw new InvalidOperationException($"{type.Name} isn't in {nameof(RexJsonContext)}.");

    private async Task ReceiveLoopAsync(CancellationToken cancellationToken)
    {
        // Return to the caller at once; the loop runs until the connection closes or the client is disposed.
        await Task.Yield();

        try
        {
            while (await ReceiveAsync(cancellationToken) is { } message)
            {
                using (message)
                {
                    // Events go to subscribers, and any message type this client doesn't know is skipped.
                    if (TypeOf(message) == EventTypeName)
                    {
                        Dispatch(message);
                    }
                    else if (TypeOf(message) == RexFrame.Response.TypeName
                        && message.RootElement.TryGetProperty("id", out var id) && id.GetString() is { } key
                        && pending.TryGetValue(key, out var completion))
                    {
                        completion.TrySetResult(message.RootElement.Clone());
                    }
                }
            }
        }
        catch (Exception ex) when (ex is OperationCanceledException or WebSocketException or IOException or ObjectDisposedException)
        {
        }

        foreach (var completion in pending.Values)
        {
            completion.TrySetException(new RexProtocolException("The connection to the Rex server closed."));
        }

        closed.TrySetResult();
    }

    /// <summary>
    /// Reads one whole message. Never cancel a pending receive mid-way: a cancelled ReceiveAsync aborts the socket.
    /// </summary>
    /// <remarks>Only one receive runs at a time, so the message is read into one reused buffer.</remarks>
    private async Task<JsonDocument?> ReceiveAsync(CancellationToken cancellationToken)
    {
        received.ResetWrittenCount();

        while (true)
        {
            var result = await socket.ReceiveAsync(received.GetMemory(16 * 1024), cancellationToken);

            if (result.MessageType == WebSocketMessageType.Close)
            {
                return null;
            }

            received.Advance(result.Count);

            if (result.EndOfMessage)
            {
                // Parse a copy, so the document doesn't point into the buffer the next message reuses.
                return JsonDocument.Parse(received.WrittenMemory.ToArray());
            }
        }
    }

    private async Task SendAsync<T>(T frame, JsonTypeInfo<T> typeInfo, CancellationToken cancellationToken)
    {
        var bytes = JsonSerializer.SerializeToUtf8Bytes(frame, typeInfo);

        await sendLock.WaitAsync(cancellationToken);
        try
        {
            await socket.SendAsync(bytes, WebSocketMessageType.Text, endOfMessage: true, cancellationToken);
        }
        finally
        {
            sendLock.Release();
        }
    }

    private static string? TypeOf(JsonDocument message)
        => message.RootElement.TryGetProperty("type", out var type) ? type.GetString() : null;

    private const string EventTypeName = "event";

    private sealed class Subscription(RexApiClient client, Action<RexEvent> handler) : IDisposable
    {
        private int disposed;

        public void Dispose()
        {
            if (Interlocked.Exchange(ref disposed, 1) == 0)
            {
                client.Unsubscribe(handler);
            }
        }
    }
}
