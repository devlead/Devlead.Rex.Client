namespace Devlead.Rex.Client.Sample.Commands.Block;

/// <summary>
/// Calls any method of a block with <see cref="IRexClient.CallBlockMethodAsync"/>, as rex block call does, and prints
/// its result. It needs API revision 57.
/// </summary>
public sealed class CallCommand(IAnsiConsole console, RexEnvironment environment, IRexClientFactory clients)
    : AsyncCommand<BlockCallSettings>
{
    public override async Task<int> ExecuteAsync(CommandContext context, BlockCallSettings settings, CancellationToken cancellationToken)
    {
        if (settings.Block is not { } block && !RexTerminal.TryGetBlock(environment, console, out block))
        {
            return 1;
        }

        await using var rex = await clients.CreateAsync(settings.ForceCli, cancellationToken);
        if (!await rex.SupportsAsync(RexApiFeature.BlockMethods, cancellationToken))
        {
            console.MarkupLineInterpolated(
                $"[red]{rex.Transport} uses API revision {await rex.GetApiRevisionAsync(cancellationToken)}; calling block methods needs {RexApiFeature.BlockMethods.Revision}.[/]");
            return 1;
        }

        var args = settings.Args is { Length: > 0 } json ? JsonElement.Parse(json) : (JsonElement?)null;
        var result = await rex.CallBlockMethodAsync(block, settings.Method, args, cancellationToken);

        console.Write(new Text(Indented(result) + Environment.NewLine));
        console.MarkupLineInterpolated($"[grey]Called {settings.Method} on {block} through {rex.Transport}.[/]");
        return 0;
    }

    private static string Indented(JsonElement json)
    {
        var buffer = new System.Buffers.ArrayBufferWriter<byte>();
        using (var writer = new Utf8JsonWriter(buffer, new JsonWriterOptions { Indented = true, Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping }))
        {
            json.WriteTo(writer);
        }

        return Encoding.UTF8.GetString(buffer.WrittenSpan);
    }
}
