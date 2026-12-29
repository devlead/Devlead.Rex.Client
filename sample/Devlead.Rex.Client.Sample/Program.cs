using Devlead.Rex.Client.Sample.Commands.Block;
using Devlead.Rex.Client.Sample.Commands.Config;
using Devlead.Rex.Client.Sample.Commands.Events;
using Devlead.Rex.Client.Sample.Commands.Files;
using Devlead.Rex.Client.Sample.Commands.Forward;
using Devlead.Rex.Client.Sample.Commands.Info;
using Devlead.Rex.Client.Sample.Commands.Layout;
using Devlead.Rex.Client.Sample.Commands.Status;
using Devlead.Rex.Client.Sample.Commands.Terminal;
using Devlead.Rex.Client.Sample.Extensions;

public partial class Program
{
    static partial void AddServices(IServiceCollection services)
        => services
            .AddRexClient(appName: "rexsample")
            .AddSample();

    static partial void ConfigureApp(AppServiceConfig appServiceConfig)
    {
        appServiceConfig.SetApplicationName("rexsample");

        appServiceConfig.AddBranch("info", info =>
        {
            info.SetDescription("Where the app runs, and what the Rex server knows.");

            info.AddCommand<EnvCommand>("env")
                .WithDescription("Shows the Rex environment and the transport the client factory picks.")
                .WithExample("info", "env");

            info.AddCommand<SessionsCommand>("sessions")
                .WithDescription("Lists the server's sessions, through a direct Rex API call.")
                .WithExample("info", "sessions");

            info.AddCommand<ServerCommand>("server")
                .WithDescription("Shows the server's version, API revision, sessions and Tailscale status, as rex server status does.")
                .WithExample("info", "server", "--host", "Rex Angus");

            info.AddCommand<HostsCommand>("hosts")
                .WithDescription("Lists the hosts the server knows, through a direct Rex API call.")
                .WithExample("info", "hosts");

            info.AddCommand<TypesCommand>("types")
                .WithDescription("Lists the kinds of block the server can make, block plugins' included, as rex block types does. Needs API revision 57.")
                .WithExample("info", "types");

            info.AddCommand<KeymapCommand>("keymap")
                .WithDescription("Shows what each key does as the server resolves it, block-type bindings and block action keys included, as rex keymap does.")
                .WithExample("info", "keymap");
        });

        appServiceConfig.AddBranch("block", block =>
        {
            block.SetDescription("Call the methods blocks provide.");

            block.AddCommand<CallCommand>("call")
                .WithDescription("Calls a block's method by its short name and prints the result, as rex block call does. Needs API revision 57.")
                .WithExample("block", "call", "-b", "block:1", "go_to", "{\"path\":\"~/src\"}");
        });

        appServiceConfig.AddBranch("layout", layout =>
        {
            layout.SetDescription("Panes, tabs and layouts.");

            layout.AddCommand<SplitCommand>("split")
                .WithDescription("Opens a pane beside this one, running a command, or a block of another flavor, on this host or another.")
                .WithExample("layout", "split", "--side", "below", "--ratio", "30", "git", "status")
                .WithExample("layout", "split", "--side", "left", "--ratio", "25", "--flavor", "com.superlogical.fs.browser")
                .WithExample("layout", "split", "--host", "Rex Angus", "htop");

            layout.AddCommand<OpenCommand>("open")
                .WithDescription("Opens files or folders in a pane beside this one, in the block the server picks for their type. Needs API revision 64.")
                .WithExample("layout", "open", "report.csv")
                .WithExample("layout", "open", "--side", "below", "--with", "com.superlogical.viewer.file", "data.json");

            layout.AddCommand<WindowCommand>("window")
                .WithDescription("Opens a tab with a three-pane layout, then reads it back, relabels, zooms and swaps panes.")
                .WithExample("layout", "window", "--keep");

            layout.AddCommand<ShowCommand>("show")
                .WithDescription("Shows the layout of the tab this pane is in.")
                .WithExample("layout", "show");
        });

        appServiceConfig.AddBranch("config", config =>
        {
            config.SetDescription("The server's configuration file, init.lua.");

            config.AddCommand<ReloadCommand>("reload")
                .WithDescription("Makes the server read init.lua again and restart the block plugins it declares, then lists its problems.")
                .WithExample("config", "reload");
        });

        appServiceConfig.AddBranch("files", files =>
        {
            files.SetDescription("Copy files to and from a Rex host.");

            files.AddCommand<PushCommand>("push")
                .WithDescription("Copies local files or folders to a Rex host.")
                .WithExample("files", "push", "README.md", "--to", "/tmp/");

            files.AddCommand<PullCommand>("pull")
                .WithDescription("Copies files or folders from a Rex host to this machine.")
                .WithExample("files", "pull", "/tmp/README.md", "--to", ".");
        });

        appServiceConfig.AddBranch("forward", forward =>
        {
            forward.SetDescription("Forward TCP ports and Unix sockets through Rex, as ssh -L and -R do.");

            forward.AddCommand<StartCommand>("start")
                .WithDescription("Starts forwards and keeps them up until Ctrl+C.")
                .WithExample("forward", "start", "-L", "8080:localhost:80");

            forward.AddCommand<ListCommand>("list")
                .WithDescription("Lists the forwards in the session.")
                .WithExample("forward", "list");

            forward.AddCommand<CloseCommand>("close")
                .WithDescription("Closes forwards by ID, the orphaned ones, or all of them.")
                .WithExample("forward", "close", "--orphaned");

            forward.AddCommand<ParseCommand>("parse")
                .WithDescription("Parses forward specs without a server, showing what they listen on and connect to.")
                .WithExample("forward", "parse", "-L", "8080:localhost:80", "-R", "9000:localhost:3000");
        });

        appServiceConfig.AddBranch("status", status =>
        {
            status.SetDescription("Tell Rex what the program is doing.");

            status.AddCommand<ReportCommand>("report")
                .WithDescription("Reports progress, a question and completion, which Rex shows on the pane and tab (OSC 7501).")
                .WithExample("status", "report", "--steps", "10");

            status.AddCommand<ResumeCommand>("resume")
                .WithDescription("Asks Rex to start this program again after a restart, until Ctrl+C (OSC 7577).")
                .WithExample("status", "resume");
        });

        appServiceConfig.AddBranch("terminal", terminal =>
        {
            terminal.SetDescription("Type into a terminal and read its text.");

            terminal.AddCommand<SendCommand>("send")
                .WithDescription("Pastes text into a terminal and presses Enter, in one write. Needs API revision 41.")
                .WithExample("terminal", "send", "echo hello");

            terminal.AddCommand<CaptureCommand>("capture")
                .WithDescription("Prints a terminal's text, or only its live screen with --area screen (API revision 41).")
                .WithExample("terminal", "capture", "--area", "screen");
        });

        appServiceConfig.AddBranch("events", events =>
        {
            events.SetDescription("Server, session and block events.");

            events.AddCommand<WatchCommand>("watch")
                .WithDescription("Prints the events the server sends until Ctrl+C.")
                .WithExample("events", "watch");
        });
    }
}
