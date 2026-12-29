namespace Devlead.Rex.Client.Testing;

/// <summary>
/// Answers the rex CLI commands <see cref="RexCliClient"/> runs from a <see cref="FakeRexServer"/>, instead of starting rex.
/// </summary>
public sealed class FakeRexCliRunner(FakeRexServer server) : IRexCliRunner
{
    private readonly Lock gate = new();
    private readonly List<IReadOnlyList<string>> invocations = [];

    /// <summary>The arguments of every command run, in order.</summary>
    public IReadOnlyList<IReadOnlyList<string>> Invocations
    {
        get
        {
            lock (gate)
            {
                return [.. invocations];
            }
        }
    }

    public async Task<string> RunAsync(IReadOnlyList<string> args, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        lock (gate)
        {
            invocations.Add([.. args]);
        }

        try
        {
            return args switch
            {
                // The fake is every host, so -S changes nothing.
                ["-S", _, "cp", ..] => await CopyAsync(args, [.. args.Skip(3)], cancellationToken),
                ["cp", ..] => await CopyAsync(args, [.. args.Skip(1)], cancellationToken),
                _ => Run(args),
            };
        }
        catch (FakeRexException ex)
        {
            throw new RexCliException(args, 1, ex.Message);
        }
    }

    private string Run(IReadOnlyList<string> args)
        => args switch
        {
            ["split", ..] => Split(args),
            ["block", "ls", "-s", _, "--json"] => JsonSerializer.Serialize(server.ListBlocks(), RexJsonContext.Default.BlockListResponse),
            ["block", "close", var blockId] => Close(blockId),
            ["api", "call", "-s", var target, var method, var json] => Call(args, target, method, json),
            ["server", "status", "--json"] => JsonSerializer.Serialize(server.Status() with { RexVersion = server.RexVersion }, RexJsonContext.Default.ServerStatusResponse),
            ["block", "call", "-b", var blockId, var method, var json] => CallBlock(blockId, method, json),
            ["block", "types", "--json"] => server.Invoke(BlockCreatorListRequest.MethodName, Empty())!.Value.GetRawText(),
            ["block", "new", ..] => NewBlock(args),
            ["keymap", "--json"] => server.Invoke(ClientKeymapRequest.MethodName, Empty())!.Value.GetRawText(),
            ["api", "call", var method, var json] => Call(method, json),
            _ => throw new RexCliException(args, 2, "unknown command"),
        };

    /// <summary>
    /// Copies as rex cp does, between this machine and the server's <see cref="FakeRexServer.FileSystem"/>, with the
    /// paths on the server starting with a colon.
    /// </summary>
    private async Task<string> CopyAsync(IReadOnlyList<string> args, List<string> operands, CancellationToken cancellationToken)
    {
        var recursive = operands.Remove("-r");
        if (operands.IndexOf("-s") is >= 0 and var session)
        {
            operands.RemoveRange(session, 2);
        }

        if (operands is not [_, _, ..])
        {
            throw new RexCliException(args, 2, "cp needs a source and a destination");
        }

        var sources = operands[..^1];
        var destination = operands[^1];
        try
        {
            if (destination.StartsWith(':'))
            {
                var plan = TarBuilder.Plan(sources, recursive);
                using var tar = new MemoryStream();
                await TarBuilder.WriteAsync(plan, tar, cancellationToken);
                return server.FileSystem.ReadTar(
                    tar.ToArray(), FakeRexFileSystem.Resolve(destination[1..]), plan.Roots, plan.Entries) is { } problem
                    ? throw new RexCliException(args, 1, $"policy: {problem}")
                    : string.Empty;
            }

            var (bytes, roots, entries, size) = server.FileSystem.WriteTar(
                [.. sources.Select(source => source.TrimStart(':'))], recursive, FakeRexFileSystem.Home);
            var staging = TarExtractor.StagingDirectory(destination);
            try
            {
                var names = await TarExtractor.ExtractAsync(new MemoryStream(bytes), staging, new TarLimits(roots, entries, size), cancellationToken);
                TarExtractor.Commit(staging, names, destination);
                return string.Empty;
            }
            finally
            {
                TarExtractor.Clean(staging);
            }
        }
        catch (Exception ex) when (ex is IOException or ArgumentException or RexCopyException)
        {
            throw new RexCliException(args, 1, ex.Message);
        }
    }

    private string Split(IReadOnlyList<string> arguments)
    {
        List<string> args = [.. arguments];
        var dashes = args.IndexOf("--") is >= 0 and var index ? index : args.Count;
        string Option(string name) => args[args.IndexOf(name) + 1];
        string Flag(string name) => args.First(arg => arg.StartsWith(name + "=", StringComparison.Ordinal))[(name.Length + 1)..];

        var split = Enum.Parse<RexSplit>(Flag("--split"), ignoreCase: true);
        var newIsBefore = split is RexSplit.Left or RexSplit.Above;
        var share = int.Parse(Option("--ratio"), CultureInfo.InvariantCulture) / 100.0;

        // The CLI never gives up the pane it creates, which is why its panes stay at 80x24.
        var result = server.Invoke(new NewSplitRequest(
            server.SessionId,
            Option("-b"),
            split is RexSplit.Left or RexSplit.Right ? RexDirection.Horizontal : RexDirection.Vertical,
            newIsBefore ? NewSplitRequest.Before : NewSplitRequest.After,
            newIsBefore ? share : 1 - share,
            Flag("--focus") == "true",
            new(new(
                NewSplitRequest.TerminalFlavor,
                Option("--label"),
                JsonSerializer.SerializeToElement(
                    new TerminalOptions([.. args.Skip(dashes + 1)], Flag("--shell"), Option("-c")),
                    RexJsonContext.Default.TerminalOptions)))));

        return JsonSerializer.Serialize(result, RexJsonContext.Default.NewSplitResponse);
    }

    private string Close(string blockId)
    {
        server.Invoke(new BlockCloseRequest(server.SessionId, blockId));
        return string.Empty;
    }

    /// <summary>Calls a terminal's method as rex block call does: the method without its prefix, and only the arguments.</summary>
    private string CallBlock(string blockId, string method, string json)
    {
        using var args = JsonDocument.Parse(json);
        var buffer = new System.Buffers.ArrayBufferWriter<byte>();
        using (var writer = new Utf8JsonWriter(buffer))
        {
            writer.WriteStartObject();
            writer.WriteString("block_id", blockId);
            writer.WriteString("method", method);
            writer.WritePropertyName("args");
            args.RootElement.WriteTo(writer);
            writer.WriteEndObject();
        }

        using var payload = JsonDocument.Parse(buffer.WrittenMemory);
        // From revision 57 rex block call goes through block.method, which reaches any block with the method.
        return server.Invoke(
            server.ApiRevision >= RexApiFeature.PluginTerminals.Revision ? BlockMethodRequest<RexEmptyResponse>.MethodName : $"com.superlogical.terminal.{method}",
            payload.RootElement)?.GetRawText() ?? "{}";
    }

    /// <summary>
    /// rex block new [--host HOST] FLAVOR [OPTIONS]: session.new_block, then session.move_block beside -b, as rex does.
    /// It prints the new block's ID.
    /// </summary>
    private string NewBlock(IReadOnlyList<string> arguments)
    {
        List<string> args = [.. arguments.Skip(2)];
        string? Option(string name) => args.IndexOf(name) is >= 0 and var at ? args[at + 1] : null;
        string? Flag(string name) => args.FirstOrDefault(arg => arg.StartsWith(name + "=", StringComparison.Ordinal))?[(name.Length + 1)..];
        var positional = new List<string>();
        for (var at = 0; at < args.Count; at++)
        {
            if (args[at] is "-b" or "--ratio" or "--label" or "--host" or "-H")
            {
                at++;
            }
            else if (!args[at].StartsWith('-'))
            {
                positional.Add(args[at]);
            }
        }

        var hosts = server.Invoke(new HostsListRequest());
        var host = Option("--host") is { } named ? RexLayoutWire.HostId(named, hosts) : null;
        using var options = positional is [_, var json, ..] ? JsonDocument.Parse(json) : null;
        var created = server.Invoke(new SessionNewBlockRequest(
            server.SessionId, positional[0], Option("--label"), options?.RootElement.Clone(), host));

        var split = Enum.Parse<RexSplit>(Flag("--split") ?? "right", ignoreCase: true);
        var share = int.Parse(Option("--ratio") ?? "50", CultureInfo.InvariantCulture) / 100.0;
        server.Invoke(RexLayoutWire.MoveBeside(server.SessionId, created.BlockId!, Option("-b")!, split, share));
        if (Flag("--focus") is null or "true")
        {
            server.Invoke(new FocusBlockRequest(server.SessionId, created.BlockId!));
        }

        return created.BlockId + Environment.NewLine;
    }

    private string Call(string method, string json)
    {
        using var payload = JsonDocument.Parse(json);
        return server.Invoke(method, payload.RootElement)?.GetRawText() ?? "{}";
    }

    private static JsonElement Empty()
    {
        using var document = JsonDocument.Parse("{}");
        return document.RootElement.Clone();
    }

    private string Call(IReadOnlyList<string> args, string target, string method, string json)
    {
        // As rex does, -s takes the session or a block in it, and a closed block names nothing.
        if (target != server.SessionId && server.Blocks.All(block => block.BlockId != target))
        {
            throw new RexCliException(args, 1, $"Error: session target \"{target}\" not found");
        }

        using var payload = JsonDocument.Parse(json);
        return server.Invoke(method, payload.RootElement)?.GetRawText() ?? "{}";
    }
}
