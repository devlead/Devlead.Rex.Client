using System.Diagnostics.CodeAnalysis;

namespace Devlead.Rex.Client.Sample.Hosting;

/// <summary>
/// Checks that the app runs in a Rex terminal, and builds commands that start the sample again in another pane.
/// </summary>
public static class RexTerminal
{
    /// <summary>Gets this pane's block, or says what's missing.</summary>
    public static bool TryGetBlock(RexEnvironment environment, IAnsiConsole console, [NotNullWhen(true)] out string? block)
    {
        block = environment.Block;
        if (block is null)
        {
            console.MarkupLine($"[red]{RexEnvironment.BlockVariable} isn't set. Run the sample in a Rex terminal.[/]");
        }

        return block is not null;
    }

    /// <summary>
    /// The command line that runs the sample with <paramref name="arguments"/>, from its apphost or through dotnet.
    /// </summary>
    public static IReadOnlyList<string> Sample(params string[] arguments)
    {
        var process = Environment.ProcessPath ?? throw new InvalidOperationException("The sample's own path isn't known.");
        return string.Equals(Path.GetFileNameWithoutExtension(process), "dotnet", StringComparison.OrdinalIgnoreCase)
            ? [process, typeof(RexTerminal).Assembly.Location, .. arguments]
            : [process, .. arguments];
    }
}
