# Devlead.Rex.Client

[![NuGet](https://img.shields.io/nuget/v/Devlead.Rex.Client.svg)](https://www.nuget.org/packages/Devlead.Rex.Client)
[![NuGet](https://img.shields.io/nuget/v/Devlead.Rex.Client.Testing.svg?label=Devlead.Rex.Client.Testing)](https://www.nuget.org/packages/Devlead.Rex.Client.Testing)

A .NET client for [Rex](https://superlogical.com/): open panes, tabs and layouts, copy files, forward ports, follow events and report program status, from a program running in a Rex terminal.

The client talks to the Rex server's API over the pipe or socket in `REX_SERVER`, and falls back to the `rex` CLI when the API can't be reached.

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

### Copying files

```csharp
var result = await copier.CopyToAsync(          // IRexFileCopier
    ["./publish"], "/srv/app", new RexCopyOptions(Host: "build-box", Recursive: true), cancellationToken);
```

`CopyFromAsync` copies the other way. Both report progress through `RexCopyOptions.Progress`.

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

This library speaks revisions 31 to 41 (`RexApiRevision.Oldest` and `RexApiRevision.Latest`). `RexApiRevision` sets which of them a client accepts:

| Setting | Asks for | Accepts | Use it to |
|---|---|---|---|
| `new RexApiRevision.Negotiate()` (the default) | 41 | 31 to 41 | Work with every server, with the features of its revision. |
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

What can go wrong, and what to do:

| Error | When | Fix |
|---|---|---|
| `ArgumentOutOfRangeException` | A setting names a revision outside 31 to 41, or a `Range` minimum above its maximum. | Use a revision this library speaks. |
| `RexProtocolException` at connect | The server answered with a revision the setting doesn't accept, such as a 1.0.1 server and `Exact(41)`. The message names both and the fix. `RexClientFactory` falls back to the `rex` CLI then. | Update the server, or widen the setting. |
| `RexUnsupportedException` (a `NotSupportedException`) | A feature needs a newer revision than the connection uses. Thrown before anything is sent. The message says whether the server or the setting holds it back. | Check `IRexClient.SupportsAsync` or `RexApiClient.Supports` first and pick another way, update the server, or widen the setting. |

`RexApiClient.ServerApiRevision` and `IRexClient.GetApiRevisionAsync` say which revision a connection uses. Through the `rex` CLI it's the server's, from `rex server status`.

Revision 41 also adds fields the client reads where they help: `RexEvent.Session.BlockClosedReason` says why a block closed (null on 31). Fields it doesn't know are ignored, so a newer server doesn't break it.

### Server status

`IRexClient.GetServerStatusAsync` reports what `rex server status` shows: the Rex version, the API revisions the server speaks, its process and start time, how many sessions it has, where it listens, and built-in Tailscale's state. Every revision supports it. Through the API it asks `server.status` and `server.version`; through the CLI it runs `rex server status --json`, which also settles `GetApiRevisionAsync`.

```csharp
var status = await rex.GetServerStatusAsync(cancellationToken);
Console.WriteLine($"Rex {status.RexVersion}, API revision {status.ApiRevision}, {status.SessionCount} sessions");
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

`FakeRexServer.ApiRevision` sets the revision the fake speaks, 41 unless set; set 31 to test an app against Rex 1.0.1. `RexVersion` sets the version its status reports. `SetTerminalText` and `TerminalText` stand in for what a pane shows.

## Sample

[sample/Devlead.Rex.Client.Sample](sample/Devlead.Rex.Client.Sample) is a console app, built on [Devlead.Console](https://www.nuget.org/packages/Devlead.Console), with a small command per feature. Run it in a Rex terminal:

```
dotnet run --project sample/Devlead.Rex.Client.Sample -- --help
dotnet run --project sample/Devlead.Rex.Client.Sample -- layout window
```

| Branch | Commands |
|---|---|
| `info` | `env`, `sessions`, `hosts`, `server` |
| `layout` | `split`, `window`, `show` |
| `files` | `push`, `pull` |
| `forward` | `start`, `list`, `close`, `parse` |
| `status` | `report`, `resume` |
| `terminal` | `send`, `capture` |
| `events` | `watch` |

The commands that call the API directly (`info`, `events`) take `--revision negotiate|31|31-41`. `info server` also takes `--cli`, to read the status through the `rex` CLI.

## Building

```
dotnet cake.cs
```

This builds, tests, packs, and runs the sample against the packages. In a Rex terminal it also runs the live tests in `src/Devlead.Rex.Client.IntegrationTests` against the terminal's own Rex server.

## License

MIT, see [LICENSE](LICENSE). The package icon isn't MIT licensed, see [icon/LICENSE.md](icon/LICENSE.md).
