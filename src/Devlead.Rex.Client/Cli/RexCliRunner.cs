using System.Diagnostics;
using Devlead.Rex.Client.Processes;

namespace Devlead.Rex.Client.Cli;

/// <summary>
/// Runs the rex on PATH without a shell or a console window.
/// </summary>
public sealed class RexCliRunner : IRexCliRunner
{
    public async Task<string> RunAsync(IReadOnlyList<string> args, CancellationToken cancellationToken)
    {
        var startInfo = new ProcessStartInfo(ExecutableResolver.Resolve("rex"), args)
        {
            UseShellExecute = false,
            CreateNoWindow = true,

            // RunAndCaptureTextAsync captures only what's redirected, and refuses to run otherwise.
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };

        var output = await Process.RunAndCaptureTextAsync(startInfo, cancellationToken);
        cancellationToken.ThrowIfCancellationRequested();

        return output.ExitStatus.ExitCode == 0
            ? output.StandardOutput
            : throw new RexCliException(args, output.ExitStatus.ExitCode, output.StandardError.Trim());
    }
}
