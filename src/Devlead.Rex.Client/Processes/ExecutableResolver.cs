namespace Devlead.Rex.Client.Processes;

/// <summary>
/// Resolves a command name the way a Windows shell does.
/// </summary>
/// <remarks>
/// Process.Start only appends .exe, but shells try .com first. Rex ships a console rex.com next to a GUI rex.exe,
/// and starting the GUI one makes its child get a new console window that flashes on screen.
/// </remarks>
public static class ExecutableResolver
{
    private static readonly string[] Extensions = [".com", ".exe"];

    public static string Resolve(string command)
    {
        if (!OperatingSystem.IsWindows()
            || Path.HasExtension(command)
            || command.IndexOfAny(['\\', '/']) >= 0)
        {
            return command;
        }

        var directories = (Environment.GetEnvironmentVariable("PATH") ?? string.Empty)
            .Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        foreach (var directory in directories)
        {
            foreach (var extension in Extensions)
            {
                var candidate = Path.Combine(directory, command + extension);
                if (File.Exists(candidate))
                {
                    return candidate;
                }
            }
        }

        return command;
    }
}
