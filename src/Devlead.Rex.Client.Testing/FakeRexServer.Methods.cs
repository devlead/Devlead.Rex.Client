using System.Text.Json.Serialization.Metadata;

namespace Devlead.Rex.Client.Testing;

public sealed partial class FakeRexServer
{
    /// <summary>Calls a method with a typed request, as <see cref="RexApiClient.CallAsync{TResponse}"/> does.</summary>
    /// <exception cref="FakeRexException">The method answered with an error.</exception>
    public TResponse Invoke<TResponse>(IRexRequest<TResponse> request)
    {
        var payload = JsonSerializer.SerializeToElement(request, TypeInfo(request.GetType()));
        var typeInfo = (JsonTypeInfo<TResponse>)TypeInfo(typeof(TResponse));
        return Invoke(request.Method, payload) is { } result
            ? result.Deserialize(typeInfo)!
            : JsonSerializer.Deserialize("{}", typeInfo)!;
    }

    /// <summary>Calls a method with a JSON payload, as the control protocol does.</summary>
    /// <returns>The response payload, or null for a method without a result.</returns>
    /// <exception cref="FakeRexException">The method answered with an error.</exception>
    public JsonElement? Invoke(string method, JsonElement payload) => Invoke(method, payload, caller: null);

    /// <param name="method">The method.</param>
    /// <param name="payload">Its payload.</param>
    /// <param name="caller">The control connection that called it, or null for the CLI and the fake client.</param>
    private JsonElement? Invoke(string method, JsonElement payload, ControlConnection? caller)
    {
        lock (gate)
        {
            try
            {
                if (failures.TryGetValue(method, out var failure))
                {
                    throw failure;
                }

                var result = method switch
                {
                    TargetResolveRequest.MethodName => Resolve(Read(payload, RexJsonContext.Default.TargetResolveRequest)),
                    SessionAttachRequest.MethodName => Attach(Read(payload, RexJsonContext.Default.SessionAttachRequest), caller),
                    NewSplitRequest.MethodName => NewSplit(Read(payload, RexJsonContext.Default.NewSplitRequest)),
                    DisownBlockRequest.MethodName => Disown(Read(payload, RexJsonContext.Default.DisownBlockRequest)),
                    ResizePaneRequest.MethodName => Resize(Read(payload, RexJsonContext.Default.ResizePaneRequest)),
                    SetBlockLabelRequest.MethodName => SetLabel(Read(payload, RexJsonContext.Default.SetBlockLabelRequest)),
                    SessionViewRequest.MethodName => View(Read(payload, RexJsonContext.Default.SessionViewRequest)),
                    BlockCloseRequest.MethodName => Close(Read(payload, RexJsonContext.Default.BlockCloseRequest)),
                    SessionListRequest.MethodName => ListSessions(),
                    SessionCreateRequest.MethodName => CreateSession(),
                    SessionDestroyRequest.MethodName => DestroySession(Read(payload, RexJsonContext.Default.SessionDestroyRequest)),
                    SessionNewBlockRequest.MethodName => NewBlock(Read(payload, RexJsonContext.Default.SessionNewBlockRequest), caller),
                    SessionListBlocksRequest.MethodName => ListSessionBlocks(Read(payload, RexJsonContext.Default.SessionListBlocksRequest), caller),
                    SessionListClientsRequest.MethodName => ListClients(Read(payload, RexJsonContext.Default.SessionListClientsRequest)),
                    SessionOwnBlockRequest.MethodName => OwnBlocks(Read(payload, RexJsonContext.Default.SessionOwnBlockRequest), caller),
                    TunnelInfoRequest.MethodName => TunnelInfo(Read(payload, RexJsonContext.Default.TunnelInfoRequest)),
                    DataConnectRequest.MethodName => DataConnect(Read(payload, RexJsonContext.Default.DataConnectRequest), caller),
                    HostsListRequest.MethodName => ListHosts(),
                    ServerStatusRequest.MethodName => ServerStatus(),
                    ServerVersionRequest.MethodName => ServerVersion(),
                    FsUploadBeginRequest.MethodName => BeginUpload(Read(payload, RexJsonContext.Default.FsUploadBeginRequest)),
                    FsDownloadBeginRequest.MethodName => BeginDownload(Read(payload, RexJsonContext.Default.FsDownloadBeginRequest)),
                    NewWindowRequest.MethodName => NewWindow(Read(payload, RexJsonContext.Default.NewWindowRequest)),
                    FocusBlockRequest.MethodName => FocusBlock(Read(payload, RexJsonContext.Default.FocusBlockRequest)),
                    ZoomBlockRequest.MethodName => Zoom(Read(payload, RexJsonContext.Default.ZoomBlockRequest)),
                    SwapBlocksRequest.MethodName => Swap(Read(payload, RexJsonContext.Default.SwapBlocksRequest)),
                    SetWindowLabelRequest.MethodName => SetWindowLabel(Read(payload, RexJsonContext.Default.SetWindowLabelRequest)),
                    CloseWindowRequest.MethodName => CloseWindow(Read(payload, RexJsonContext.Default.CloseWindowRequest)),
                    TerminalInputRequest.MethodName => TerminalInput(Read(payload, RexJsonContext.Default.TerminalInputRequest)),
                    TerminalFormatRequest.MethodName => TerminalFormat(Read(payload, RexJsonContext.Default.TerminalFormatRequest)),
                    TerminalBlobReadRequest.MethodName => TerminalBlobRead(Read(payload, RexJsonContext.Default.TerminalBlobReadRequest)),
                    BlockMethodRequest<RexEmptyResponse>.MethodName => BlockMethod(payload),
                    MoveBlockRequest.MethodName => MoveBlock(Read(payload, RexJsonContext.Default.MoveBlockRequest)),
                    BlockCreatorListRequest.MethodName => BlockCreatorList(),
                    PluginRestartRequest.MethodName => PluginRestart(Read(payload, RexJsonContext.Default.PluginRestartRequest)),
                    OpenItemsRequest.MethodName => OpenItems(Read(payload, RexJsonContext.Default.OpenItemsRequest)),
                    ConfigReloadRequest.MethodName => ConfigReload(),
                    ClientKeymapRequest.MethodName => Keymap(),
                    _ => throw new FakeRexException("unknown_method", 404, $"Unknown method {method}"),
                };

                calls.Add(new FakeRexCall(method, payload.GetRawText()));
                return result;
            }
            catch (FakeRexException ex)
            {
                calls.Add(new FakeRexCall(method, payload.GetRawText(), ex.Code));
                throw;
            }
        }
    }

    /// <summary>The panes in the session, as rex block ls --json prints them.</summary>
    public BlockListResponse ListBlocks()
    {
        lock (gate)
        {
            return new([.. blocks.Select(block => new BlockListResponse.ListedBlock(block.BlockId, block.Label, block.WindowId, block.Flavor, block.Host))]);
        }
    }

    private JsonElement? Resolve(TargetResolveRequest request)
    {
        // An empty query with a context block resolves the session holding that block, as rex whoami does.
        var found = request.Queries is [var query, ..]
            && (query == SessionId || IndexOf(query) >= 0 || (query.Length == 0 && request.Context?.BlockId is { } context && IndexOf(context) >= 0));
        return Write(
            new TargetResolveResponse(
            [
                found
                    ? new(TargetResolveResponse.Resolved, new(SessionId))
                    : new("not_found", null),
            ]),
            RexJsonContext.Default.TargetResolveResponse);
    }

    private JsonElement? Attach(SessionAttachRequest request, ControlConnection? caller)
    {
        CheckSession(request.SessionId);
        caller?.Client.Sessions.Add(request.SessionId);
        return null;
    }

    private JsonElement? Disown(DisownBlockRequest request)
    {
        CheckSession(request.SessionId);
        foreach (var blockId in request.BlockIds)
        {
            var index = Find(blockId);
            blocks[index] = blocks[index] with { Owned = false };
        }

        return null;
    }

    private JsonElement? SetLabel(SetBlockLabelRequest request)
    {
        CheckSession(request.SessionId);
        var index = Find(request.BlockId);
        blocks[index] = blocks[index] with { Label = request.Label };
        return null;
    }

    private JsonElement? Close(BlockCloseRequest request)
    {
        CheckSession(request.SessionId);
        if (!CloseFsBlock(request.BlockId) && !CloseTunnel(request.BlockId))
        {
            blocks.RemoveAt(Find(request.BlockId));
            RemoveFromLayout(request.BlockId);
        }

        return null;
    }

    /// <summary>The CLI sends no session, since -s names it.</summary>
    private void CheckSession(string? sessionId)
    {
        if (sessionId is not null && sessionId != SessionId && !createdSessions.Contains(sessionId))
        {
            throw FakeRexException.NotFound("session", sessionId);
        }
    }

    private int IndexOf(string blockId) => blocks.FindIndex(block => block.BlockId == blockId);

    private int Find(string blockId)
        => IndexOf(blockId) is >= 0 and var index ? index : throw FakeRexException.NotFound("block", blockId);

    private static T Read<T>(JsonElement payload, JsonTypeInfo<T> typeInfo)
        => payload.Deserialize(typeInfo) ?? throw FakeRexException.BadRequest($"{typeof(T).Name} payload is empty");

    private static JsonElement Write<T>(T value, JsonTypeInfo<T> typeInfo) => JsonSerializer.SerializeToElement(value, typeInfo);

    private static JsonTypeInfo TypeInfo(Type type)
        => RexJsonContext.Default.GetTypeInfo(type)
            ?? throw new InvalidOperationException($"{type.Name} isn't in {nameof(RexJsonContext)}.");
}
