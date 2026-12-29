# Devlead.Rex.Client

[![NuGet](https://img.shields.io/nuget/v/Devlead.Rex.Client.svg)](https://www.nuget.org/packages/Devlead.Rex.Client)
[![NuGet](https://img.shields.io/nuget/v/Devlead.Rex.Client.Testing.svg?label=Devlead.Rex.Client.Testing)](https://www.nuget.org/packages/Devlead.Rex.Client.Testing)

A .NET client for [Rex](https://superlogical.com/): open panes, tabs and layouts, run blocks of any flavor on this host or another, open files in the block that suits them, copy files, forward ports, follow events and report program status, from a program running in a Rex terminal.

The client talks to the Rex server's API over the pipe or socket in `REX_SERVER` (`npipe://`, `unix:///path` or, as Rex 1.1.0-preview.4 also takes it, `unix:/path`), and falls back to the `rex` CLI when the API can't be reached. It also connects to another host over HTTPS, and over plain HTTP to a server on this machine's loopback, such as `http://127.0.0.1:7297` for a [container](container/README.md). A plain HTTP server lets every caller in, so the client takes `http://` only for `127.0.0.1`, `::1` or `localhost` and leaves any other `http://` address to the `rex` CLI.

## Installation

```
dotnet add package Devlead.Rex.Client
```

## Usage

Register the client with your services. The app name shows on the status Rex displays for the program.

```csharp
services.AddRexClient(appName: "myapp");
```

The host app supplies logging (`ILogger<T>`), as any `Microsoft.Extensions.Logging` setup does.

### Panes, tabs and layouts

`IRexClientFactory` gives an `IRexClient` that uses the API when it can, or the `rex` CLI when you ask for it.

```csharp
public sealed class Layouts(RexEnvironment environment, IRexClientFactory clients)
{
    public async Task OpenAsync(CancellationToken cancellationToken)
    {
        await using var rex = await clients.CreateAsync(forceCli: false, cancellationToken);

        // One pane beside this one.
        var logs = await rex.SplitAsync(
            environment.Block!, RexSplit.Below, 30, "Logs", focus: false, Environment.CurrentDirectory,
            ["dotnet", "watch"], cancellationToken);

        // A tab with a whole layout, opened in one call.
        var layout = new RexLayout.Split(
            RexDirection.Horizontal,
            0.5,
            new RexLayout.Terminal("Server", ["dotnet", "run"]),
            new RexLayout.Terminal("Tests", ["dotnet", "test"], Options: new RexTerminalOptions { KeepOpen = true }));
        var window = await rex.NewWindowAsync(environment.Block!, "Dev", layout, focus: true, cancellationToken);

        // Read it back, and work with its panes.
        var tree = await rex.GetWindowLayoutAsync(window.BlockIds[0], cancellationToken);
        await rex.ZoomBlockAsync(window.BlockIds[1], zoom: true, cancellationToken);
    }
}
```

### Typing into and reading a terminal

```csharp
// Paste a command and press Enter, in one write. Needs API revision 41 (Rex 1.0.2-preview.3).
if (await rex.SupportsAsync(RexApiFeature.TerminalInput, cancellationToken))
{
    await rex.SendInputAsync(logs, RexInput.Submit("dotnet --info"), cancellationToken);
}

// Read the text back: all of it on any revision, or only the live screen on 41.
var all = await rex.CaptureAsync(logs, null, cancellationToken);
var screen = await rex.CaptureAsync(logs, new RexCapture(Area: new RexCaptureArea.LiveScreen()), cancellationToken);
```

`RexInput` parts are `Text` (sent as it is), `Paste` and `Key` (such as `enter`, `tab` or `ctrl+c`). Captures longer than one reply are read to the end.

On API revision 57 (Rex 1.1.0-preview.1) both reach the terminal of any block that has one, such as the file browser or a block plugin's, not just shells. Before that they reach only shells.

### Blocks of any flavor, and on other hosts

Rex 1.1.0-preview.1 can make blocks of any flavor its server offers, Rex's own and block plugins', and run a block on another of the server's hosts while it shows in this session.

```csharp
// What the server can make, as rex block types lists it. Needs API revision 57.
var types = await rex.GetBlockTypesAsync(cancellationToken);

// A file browser beside this pane. RexLayout.Block takes any flavor, with its options as JSON, in any layout.
var files = await rex.SplitAsync(
    environment.Block!, RexSplit.Left, 0.25, RexLayout.Block.FileBrowser("Files", "~/src"), focus: false, cancellationToken);

// A terminal on another host, in this session, as rex split --host does. The host is a label or ID from rex hosts.
var build = await rex.NewBlockAsync(
    environment.Block!, RexSplit.Below, 0.3, new RexLayout.Terminal("Build", ["make"]), host: "studio", focus: false, cancellationToken);
```

`NewBlockAsync` opens one `Terminal` or `Block`. With a host it needs `RexApiFeature.RemoteBlocks` (revision 57); without one it works on every revision. `RexBlock.Flavor` and `RexBlock.Host` say what a pane is and where it runs. `RexFlavors` names the flavors Rex comes with, including the file viewer from Rex 1.1.0-preview.2, which `RexLayout.Block.FileViewer("~/report.csv")` opens on a path.

### Opening files

Rex 1.1.0-preview.2 opens files and folders in the block that suits their type, as Enter in the file browser does: the file viewer shows text, CSV and TSV as tables, JSON, pictures and archives, and a block plugin can claim types of its own. The `open.handlers` setting in `init.lua` picks the block for a type.

```csharp
// Opens report.csv below this pane, in the block the server picks. Needs API revision 64.
var opened = await rex.OpenItemsAsync(
    environment.Block!, ["report.csv", "data.json"], new RexOpenOptions(Side: RexSplit.Below), cancellationToken);
Console.WriteLine($"{opened.BlockId} is a {opened.Flavor} block for {opened.MediaType}");

// Or with a given flavor, even one that doesn't claim the type.
await rex.OpenItemsAsync(environment.Block!, ["notes.md"], new RexOpenOptions(With: RexFlavors.FileViewer), cancellationToken);
```

Relative paths are made absolute here, as the server needs them, and the files must be on the server's machine. The new block goes on the right of or below the opener, or on its longer side when `Side` is null, and gets focus. `RexBlockType.Opens` lists the types each block type takes, with `Fallback` on a claim that is used only when nothing else claims the type, such as the viewer's `*/*`. `RexBlockType.Keys` lists a block type's default keys, each with the block method it calls, from Rex 1.1.0-preview.4 (revision 69); they are the same for every flavor of a creator, and empty on older servers.

### Calling block methods

`IRexClient.CallBlockMethodAsync` calls any method a block provides by its short name, as `rex block call` does, and returns its result as JSON. `help.all` and `rex block inspect` list each block's methods. It needs `RexApiFeature.BlockMethods` (revision 57). `RexBlockMethods` wraps the methods of the file browser (Rex 1.1.0-preview.3) and the file viewer (Rex 1.1.0-preview.4):

```csharp
await rex.GoToFolderAsync(browser, "~/src", cancellationToken);
var selected = await rex.GetSelectedItemsAsync(browser, cancellationToken); // RexFileItem: kind, name, path, media type, size
await rex.RenameAsync(browser, "notes-old.md", path: null, cancellationToken); // null renames the selected item
await rex.ShowViewAsync(viewer, RexViews.Hex, cancellationToken);

var size = await rex.CallBlockMethodAsync(terminal, "size", args: null, cancellationToken);
```

These methods return once the block has the call, before the work is done, and the block then shows how it went. An error from the block comes back as a `RexApiException` or `RexCliException` with its code:

- `method_not_found`: the server is older than the method, or the block doesn't have it.
- `not_supported`: the block is of another flavor.
- `conflict`: the block's interface isn't running yet. Without a Rex app showing the block, it starts once something touches the block, such as a key sent with `SendInputAsync`.

### Copying files

```csharp
var result = await copier.CopyToAsync(          // IRexFileCopier
    ["./publish"], "/srv/app", new RexCopyOptions(Host: "build-box", Recursive: true), cancellationToken);
```

`CopyFromAsync` copies the other way. Both report progress through `RexCopyOptions.Progress`. A host this client can't reach itself, such as one at a network plugin's address like `foo://studio`, is copied to with `rex cp`, which can.

### Forwarding ports

Specs take the same form as ssh `-L` and `-R`, with a Unix socket path in place of either end.

```csharp
await using var run = await forwarder.StartAsync(  // IRexPortForwarder
    [RexForward.ParseLocal("8080:localhost:80")], new RexForwardOptions(Host: "build-box"), cancellationToken);

await run.Completion; // Until disposed. The forwards reconnect if the server restarts.
```

### Program status

`ProgramStatusReporter` (OSC 7501) tells Rex what the program is doing, and `ProgramResumeReporter` (OSC 7577) how to start it again after a restart. Both do nothing outside a Rex terminal.

```csharp
status.Report(ProgramState.Working, "Building", progress: 40);
status.Report(ProgramState.Done, "Built");
```

### API revisions

Rex numbers its control API in revisions. The client asks for a revision when it connects, and the server answers with the one the connection uses: the one asked for, or the server's own if that is lower.

| Rex server | API revision |
|---|---|
| 1.0.1 | 31 |
| 1.0.2-preview.3 | 41 |
| 1.1.0-preview.1 | 57 |
| 1.1.0-preview.2 | 64 |
| 1.1.0-preview.4 | 69 |

This library speaks revisions 31 to 69 (`RexApiRevision.Oldest` and `RexApiRevision.Latest`). `RexApiRevision` sets which of them a client accepts:

| Setting | Asks for | Accepts | Use it to |
|---|---|---|---|
| `new RexApiRevision.Negotiate()` (the default) | 69 | 31 to 69 | Work with every server, with the features of its revision. |
| `new RexApiRevision.Range(41, 41)` | the maximum | minimum to maximum | Require a revision's features, and fail at connect on an older server. |
| `new RexApiRevision.Exact(31)` | 31 | only 31 | Pin the protocol, as this library did before it could negotiate. |

```csharp
services.AddRexClient("myapp", options => options.Revision = new RexApiRevision.Range(41, 41));

// Or for one connection.
await using var api = await RexApiClient.ConnectAsync(
    connector, endpoint, new RexConnectOptions("myapp", "1.0.0", Revision: new RexApiRevision.Exact(31)), cancellationToken);
```

The features that need more than revision 31:

| Feature | `RexApiFeature` | Revision |
|---|---|---|
| `IRexClient.SendInputAsync` | `TerminalInput` | 41 |
| `IRexClient.CaptureAsync` with `RexCapture.Area` | `TerminalCaptureArea` | 41 |
| Input and capture on any block with a terminal, such as a plugin's | `PluginTerminals` | 57 |
| `IRexClient.NewBlockAsync` with a host | `RemoteBlocks` | 57 |
| `IRexClient.GetBlockTypesAsync` | `BlockTypes` | 57 |
| `IRexClient.RestartPluginAsync` | `PluginRestart` | 57 |
| `IRexClient.CallBlockMethodAsync` and `RexBlockMethods` | `BlockMethods` | 57 |
| `IRexClient.OpenItemsAsync` | `OpenItems` | 64 |

What can go wrong, and what to do:

| Error | When | Fix |
|---|---|---|
| `ArgumentOutOfRangeException` | A setting names a revision outside 31 to 69, or a `Range` minimum above its maximum. | Use a revision this library speaks. |
| `RexProtocolException` at connect | The server answered with a revision the setting doesn't accept, such as a 1.0.1 server and `Exact(41)`. The message names both and the fix. `RexClientFactory` falls back to the `rex` CLI then. | Update the server, or widen the setting. |
| `RexUnsupportedException` (a `NotSupportedException`) | A feature needs a newer revision than the connection uses. Thrown before anything is sent. The message says whether the server or the setting holds it back. | Check `IRexClient.SupportsAsync` or `RexApiClient.Supports` first and pick another way, update the server, or widen the setting. |

`RexApiClient.ServerApiRevision` and `IRexClient.GetApiRevisionAsync` say which revision a connection uses. Through the `rex` CLI it's the server's, from `rex server status`.

Revision 41 also adds fields the client reads where they help: `RexEvent.Session.BlockClosedReason` says why a block closed (null on 31). Fields it doesn't know are ignored, so a newer server doesn't break it.

### Server status

`IRexClient.GetServerStatusAsync` reports what `rex server status` shows: the Rex version, the API revisions the server speaks, its process and start time, how many sessions it has, where it listens, and built-in Tailscale's state. Every revision supports it. Through the API it asks `server.status` and `server.version`; through the CLI it runs `rex server status --json`, which also settles `GetApiRevisionAsync`.

From Rex 1.1.0-preview.1 it also reports the block plugins (`Plugins`), the network plugins with their sign-in links (`NetworkPlugins`), pairing (`Pairing`) and the device policy (`DevicePolicy`). Tailscale is a separate program there, `rex-net-tailscale`, so `Tailscale` is null on a server without it. `IRexClient.RestartPluginAsync` restarts a block plugin, on the server's own machine only.

### Reloading the configuration

`IRexClient.ReloadConfigAsync` makes the server read `init.lua` again, as `rex config reload` does, and start, restart or stop the block plugins it declares, Lua blocks included. A mistake in the file doesn't fail the call: the server keeps what last loaded, and `RexConfigReload.Diagnostics` lists the problems, with `HasErrors` when part of the file was skipped. Every revision supports it, on the server's own machine only.

```csharp
var reload = await rex.ReloadConfigAsync(cancellationToken);
foreach (var problem in reload.Diagnostics)
{
    Console.WriteLine(problem); // init.lua:2: error: parse error near 'is'
}
```

```csharp
var status = await rex.GetServerStatusAsync(cancellationToken);
Console.WriteLine($"Rex {status.RexVersion}, API revision {status.ApiRevision}, {status.SessionCount} sessions");
```

### Keymap

`IRexClient.GetKeymapAsync` reads what each key does, as `rex keymap --json` prints it, through `client.keymap` or the CLI. Every revision supports it.

- `Bindings` lists the configuration file's bindings, with the top of each key's stack first. A binding with a `BlockType` applies only while a block of that type has focus; `rex.bind` makes these from Rex 1.1.0-preview.4, and they come first.
- `Actions` lists every action a binding can name. From Rex 1.1.0-preview.4, `RexKeyAction.Keys` lists the keys that perform each block action, the default keys with the configuration file's changes. An older `rex` CLI drops them.
- `Diagnostics` lists the problems found while merging, such as a binding to an action no one offers.

```csharp
var keymap = await rex.GetKeymapAsync(cancellationToken);
foreach (var binding in keymap.Bindings.Where(binding => binding.BlockType is not null))
{
    Console.WriteLine($"{string.Join(' ', binding.Keys)} => {binding.Action} in {binding.BlockType}");
}
```

### Lower level

`RexApiClient` makes any API call (`CallAsync`) and subscribes to server, session and block events (`Subscribe`). The request and response records are in `Devlead.Rex.Client.Api.Protocol`.

## Testing

`Devlead.Rex.Client.Testing` has an in-memory Rex server and client fakes, for testing apps built on the client without Rex.

```
dotnet add package Devlead.Rex.Client.Testing
```

```csharp
var provider = new ServiceCollection()
    .AddLogging()
    .AddRexClient(appName: "myapp")
    .AddFakeRexServer(server => server.AddBlock("Menu"))
    .BuildServiceProvider();

var server = provider.GetRequiredService<FakeRexServer>();
await using var rex = await provider.GetRequiredService<IRexClientFactory>().CreateAsync(forceCli: false, cancellationToken);
await rex.SplitAsync(server.HostBlock, RexSplit.Left, 30, "Info", focus: false, "/work", ["myapp", "info"], cancellationToken);

// server.Blocks and server.Calls show what the app did.
```

`FakeRexServer.ApiRevision` sets the revision the fake speaks, 69 unless set; set 31 to test an app against Rex 1.0.1, or 41 against 1.0.2-preview.3. `RexVersion` sets the version its status reports. `SetTerminalText` and `TerminalText` stand in for what a pane shows. `AddHost` adds a host and returns its ID, `AddPlugin` and `CrashPlugin` a block plugin and its crash, and `NetworkPlugins`, `Pairing` and `DevicePolicy` set what its status reports; `RestartedPlugins` lists the restarts. `AddPlugin` takes the types a plugin opens, `OpenedItems` lists what `session.open_items` opened, choosing the block by the file's extension, and `ConfigDiagnostics` sets what `server.config_reload` reports.

## Sample

[sample/Devlead.Rex.Client.Sample](sample/Devlead.Rex.Client.Sample) is a console app, built on [Devlead.Console](https://www.nuget.org/packages/Devlead.Console), with a small command per feature. Run it in a Rex terminal:

```
dotnet run --project sample/Devlead.Rex.Client.Sample -- --help
dotnet run --project sample/Devlead.Rex.Client.Sample -- layout window
```

| Branch | Commands |
|---|---|
| `info` | `env`, `sessions`, `hosts`, `server`, `types`, `keymap` |
| `layout` | `split`, `open`, `window`, `show` |
| `block` | `call` |
| `config` | `reload` |
| `files` | `push`, `pull` |
| `forward` | `start`, `list`, `close`, `parse` |
| `status` | `report`, `resume` |
| `terminal` | `send`, `capture` |
| `events` | `watch` |

The commands that call the API directly (`info`, `events`) take `--revision negotiate|31|31-69`. `info server` also takes `--cli`, to read the status through the `rex` CLI. `layout split` takes `--flavor` and `--options` to open a block of another flavor, such as `com.superlogical.fs.browser`, and `--host` to run it on another host. `layout open` opens files in the block the server picks, or the one `--with` names. `block call` calls a block's method by its short name, such as `block call -b <id> go_to '{"path":"~/src"}'`, and prints the result.

## Building

```
dotnet cake.cs
```

This builds, tests, packs, and runs the sample against the packages. In a Rex terminal it also runs the live tests in `src/Devlead.Rex.Client.IntegrationTests` against the terminal's own Rex server.

```
dotnet cake.cs --target=Container-Test
```

This runs the live tests against a fresh Rex server in an isolated .NET SDK container, built from [container/Containerfile](container/README.md) with wslc, podman or docker, whichever it finds first. `--container-engine=podman` picks one, and `--rex-channel=stable` picks the Rex release. The tests that hand the server this machine's files or ports skip, as `REX_TEST_ISOLATED=1` tells them the server can't see them. CI runs it with docker on ubuntu-latest for pull requests and develop.

## License

MIT, see [LICENSE](LICENSE). The package icon isn't MIT licensed, see [icon/LICENSE.md](icon/LICENSE.md).
