/*****************************
 * Container engine
 *****************************/

/// <summary>
/// The container engine on this machine, wslc, podman or docker, for the commands all three share.
/// </summary>
public sealed record ContainerEngine(ICakeContext Context, string Name, FilePath Executable)
{
    private static readonly string[] Candidates = ["wslc.exe", "podman", "podman.exe", "docker", "docker.exe"];

    /// <summary>
    /// The engine named by <paramref name="name"/>, or else the first of wslc, podman and docker found.
    /// </summary>
    public static ContainerEngine Resolve(ICakeContext context, string? name)
    {
        var executable = (string.IsNullOrWhiteSpace(name)
                ? context.Tools.Resolve(Candidates)
                : context.Tools.Resolve([name, name + ".exe"]))
            ?? throw new InvalidOperationException(
                string.IsNullOrWhiteSpace(name)
                    ? "No container engine found: install wslc, podman or docker."
                    : $"The container engine {name} wasn't found.");

        var engine = executable.GetFilenameWithoutExtension().FullPath.ToLowerInvariant() switch
        {
            "wslc" => "wslc",
            "podman" => "podman",
            "docker" => "docker",
            var other => throw new InvalidOperationException($"{other} isn't a container engine this build knows: use wslc, podman or docker."),
        };

        return new ContainerEngine(context, engine, executable);
    }

    /// <summary>wslc names it remove; podman and docker name it rm.</summary>
    public string RemoveCommand => Name == "wslc" ? "remove" : "rm";

    /// <summary>Runs the engine with standard input closed, and returns its exit code and output.</summary>
    public (int ExitCode, string Output) Run(TimeSpan timeout, params string[] args)
    {
        var arguments = new ProcessArgumentBuilder();
        foreach (var arg in args)
        {
            arguments.AppendQuoted(arg);
        }

        var settings = new CommandSettings
        {
            ToolName = Name,
            ToolExecutableNames = [Executable.GetFilename().FullPath],
            ToolPath = Executable,
            ToolTimeout = timeout,
            HandleExitCode = _ => true,
            // wslc exec waits on an inherited console's input: give it an empty one.
            SetupProcessSettings = process => process.StandardInput = string.Empty,
        };

        // Paths such as /var/lib/rex are the container's: keep Git for Windows' shell from rewriting them.
        settings.EnvironmentVariables["MSYS_NO_PATHCONV"] = "1";

        try
        {
            var exitCode = Context.Command(settings, out var output, out var error, arguments);
            return (exitCode, (output + "\n" + error).Trim());
        }
        catch (TimeoutException)
        {
            return (-1, $"{Name} {string.Join(' ', args)} didn't finish within {timeout.TotalSeconds:0} seconds.");
        }
    }

    /// <summary>Like <see cref="Run"/>, but throws unless the engine succeeds.</summary>
    public string Invoke(TimeSpan timeout, params string[] args)
    {
        var (exitCode, output) = Run(timeout, args);
        return exitCode == 0
            ? output
            : throw new InvalidOperationException($"{Name} {string.Join(' ', args)} failed ({exitCode}):\n{output}");
    }

    /// <summary>A port nothing listens on at 127.0.0.1, to publish the container's on: wslc has no port command to ask.</summary>
    public static int FreeLoopbackPort()
    {
        var listener = new System.Net.Sockets.TcpListener(System.Net.IPAddress.Loopback, 0);
        listener.Start();
        try
        {
            return ((System.Net.IPEndPoint)listener.LocalEndpoint).Port;
        }
        finally
        {
            listener.Stop();
        }
    }
}
