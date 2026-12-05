using Devlead.Rex.Client.Api;
using Devlead.Rex.Client.Api.Protocol;

namespace Devlead.Rex.Client.Forwarding;

public sealed partial class RexForwardRun
{
    private const string TakeReason = "take";

    private static readonly TimeSpan FirstRetry = TimeSpan.FromMilliseconds(500);
    private static readonly TimeSpan LastRetry = TimeSpan.FromSeconds(15);

    /// <summary>Runs on the client's receive loop, so it only queues the event.</summary>
    private void OnEvent(RexEvent serverEvent) => events.Writer.TryWrite(serverEvent);

    /// <summary>Handles events one at a time, and reconnects when the connection drops, until the run stops.</summary>
    private async Task RunAsync()
    {
        await Task.Yield();

        while (!stopping.IsCancellationRequested)
        {
            var current = api;
            var waiting = events.Reader.WaitToReadAsync(stopping.Token).AsTask();
            await Task.WhenAny(waiting, current.Closed);

            while (events.Reader.TryRead(out var serverEvent))
            {
                Handle(serverEvent, current);
            }

            if (current.Closed.IsCompleted && !stopping.IsCancellationRequested)
            {
                await ReconnectAsync(current);
            }
        }
    }

    private void Handle(RexEvent serverEvent, RexApiClient current)
    {
        switch (serverEvent)
        {
            case RexEvent.Block { Name: ConnectionRequestedEvent.Name } block
                when block.SessionId == SessionId && running.TryGetValue(block.BlockId, out var forwarding):
                if (Read(block.Payload, RexJsonContext.Default.ConnectionRequestedEvent) is { } requested
                    && requested.Client == current.ClientId)
                {
                    Track(ServeRemoteAsync(forwarding, requested.Ref));
                }

                break;

            case RexEvent.Session { Type: RexEvent.Session.BlockClosed } closed when closed.SessionId == SessionId:
                Stop(BlockIdOf(closed.Payload), "the forward's block was closed on the server");
                break;

            case RexEvent.Session { Type: RexEvent.Session.BlockOwnerChanged } changed
                when changed.SessionId == SessionId
                    && String(changed.Payload, "reason") == TakeReason
                    && String(changed.Payload, "owner") is { } owner && owner != current.ClientId:
                Stop(BlockIdOf(changed.Payload), $"another client ({owner}) took the forward over");
                break;

            case RexEvent.Session { Type: RexEvent.Session.SessionDestroyed } destroyed when destroyed.SessionId == SessionId:
                Fault(new RexForwardException($"The Rex session {SessionId} was destroyed, so its forwards stopped."));
                break;
        }
    }

    /// <summary>
    /// Reconnects until it succeeds or the run stops: first resuming the client with its reconnect token, which keeps its
    /// blocks; otherwise attaching again and taking back the blocks nobody else took meanwhile.
    /// </summary>
    private async Task ReconnectAsync(RexApiClient lost)
    {
        ready = new TaskCompletionSource<RexApiClient>(TaskCreationOptions.RunContinuationsAsynchronously);
        LogConnectionLost(lost.Endpoint);
        var delay = FirstRetry;

        while (!stopping.IsCancellationRequested)
        {
            try
            {
                await Task.Delay(delay, time, stopping.Token);
            }
            catch (OperationCanceledException)
            {
                return;
            }

            RexApiClient? next = null;
            IDisposable? nextSubscription = null;
            try
            {
                next = await RexApiClient.ConnectAsync(
                    connector, lost.Endpoint, identity with { ReconnectToken = lost.ReconnectToken }, stopping.Token);
                nextSubscription = next.Subscribe(OnEvent);
                await ReclaimAsync(next, lost.ClientId, stopping.Token);

                subscription.Dispose();
                subscription = nextSubscription;
                api = next;
                await lost.DisposeAsync();
                Interlocked.Increment(ref reconnects);
                LogReconnected(next.Endpoint, next.Resumed);
                ready.TrySetResult(next);
                CompleteIfDone();
                return;
            }
            catch (Exception ex) when (ex is RexProtocolException or RexApiException
                || (ex is OperationCanceledException && stopping.IsCancellationRequested))
            {
                nextSubscription?.Dispose();
                if (next is not null)
                {
                    await next.DisposeAsync();
                }

                if (ex is OperationCanceledException)
                {
                    return;
                }

                if (ex is RexApiException refused)
                {
                    // The connection is fine, but the session or the blocks aren't: retrying won't change that.
                    Fault(new RexForwardException($"The Rex server at {lost.Endpoint} refused to resume the forwards: {refused.Message}", refused));
                    return;
                }

                delay = delay * 2 < LastRetry ? delay * 2 : LastRetry;
                LogReconnectFailed(lost.Endpoint, delay, ex.Message);
            }
        }
    }

    /// <summary>
    /// Makes the blocks this run's again after a reconnect, and stops the forwards whose blocks were closed or taken over
    /// while it was away.
    /// </summary>
    private async Task ReclaimAsync(RexApiClient next, string? previousClient, CancellationToken cancellationToken)
    {
        if (!next.Resumed)
        {
            await next.CallAsync(new SessionAttachRequest(SessionId), cancellationToken);
        }

        var blocks = ((await next.CallAsync(new SessionListBlocksRequest(SessionId), cancellationToken)).Blocks ?? [])
            .ToDictionary(block => block.BlockId, StringComparer.Ordinal);
        var reclaim = new List<string>();

        foreach (var forwarding in running.Values)
        {
            if (!blocks.TryGetValue(forwarding.BlockId, out var block))
            {
                Stop(forwarding.BlockId, "the forward's block was closed on the server while disconnected");
            }
            else if (block.Owner is { } owner && owner != next.ClientId && owner != previousClient)
            {
                Stop(forwarding.BlockId, $"another client ({owner}) took the forward over while disconnected");
            }
            else if (block.Owner != next.ClientId)
            {
                reclaim.Add(forwarding.BlockId);
            }
        }

        if (reclaim.Count > 0)
        {
            await next.CallAsync(new SessionOwnBlockRequest(SessionId, reclaim, SessionOwnBlockRequest.Take), cancellationToken);
        }
    }

    private void Stop(string? blockId, string reason)
    {
        if (blockId is not null && running.TryRemove(blockId, out var forwarding))
        {
            forwarding.Stop();
            LogStopped(forwarding.Started.Forward.Spec, reason);
            CompleteIfDone();
        }
    }

    private void CompleteIfDone()
    {
        if (running.IsEmpty)
        {
            completion.TrySetResult();
            stopping.Cancel();
        }
    }

    private void Fault(RexForwardException exception)
    {
        foreach (var blockId in running.Keys)
        {
            if (running.TryRemove(blockId, out var forwarding))
            {
                forwarding.Stop();
            }
        }

        completion.TrySetException(exception);
        stopping.Cancel();
    }

    private static string? BlockIdOf(JsonElement payload) => String(payload, "block_id");

    private static string? String(JsonElement payload, string name)
        => payload.ValueKind == JsonValueKind.Object && payload.TryGetProperty(name, out var value)
            && value.ValueKind == JsonValueKind.String
                ? value.GetString()
                : null;

    private static T? Read<T>(JsonElement payload, System.Text.Json.Serialization.Metadata.JsonTypeInfo<T> typeInfo)
        where T : class
    {
        try
        {
            return payload.ValueKind == JsonValueKind.Object ? payload.Deserialize(typeInfo) : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
