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

## Sample

[sample/Devlead.Rex.Client.Sample](sample/Devlead.Rex.Client.Sample) is a console app, built on [Devlead.Console](https://www.nuget.org/packages/Devlead.Console), with a small command per feature. Run it in a Rex terminal:

```
dotnet run --project sample/Devlead.Rex.Client.Sample -- --help
dotnet run --project sample/Devlead.Rex.Client.Sample -- layout window
```

| Branch | Commands |
|---|---|
| `info` | `env`, `sessions`, `hosts` |
| `layout` | `split`, `window`, `show` |
| `files` | `push`, `pull` |
| `forward` | `start`, `list`, `close`, `parse` |
| `status` | `report`, `resume` |
| `events` | `watch` |

## Building

```
dotnet cake.cs
```

This builds, tests, packs, and runs the sample against the packages. In a Rex terminal it also runs the live tests in `src/Devlead.Rex.Client.IntegrationTests` against the terminal's own Rex server.

## License

MIT, see [LICENSE](LICENSE). The package icon isn't MIT licensed, see [icon/LICENSE.md](icon/LICENSE.md).
