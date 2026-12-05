using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;

/// <summary>
/// Keeps every snapshot under Snapshots/{framework}/{type}/{method}/, and scrubs the machine name and the random idempotency keys.
/// </summary>
internal static partial class ModuleInit
{
    private const string TargetFrameworkMoniker = "net11.0";

    [ModuleInitializer]
    public static void Initialize()
    {
        Verifier.DerivePathInfo((_, projectDirectory, type, method) => new PathInfo(
            directory: Path.Combine(projectDirectory, "Snapshots", TargetFrameworkMoniker, type.Name, method.Name),
            typeName: "_",
            methodName: "_"));

        // Forward client labels default to the machine name, which differs on every build agent.
        VerifierSettings.ScrubMachineName();

        VerifierSettings.AddScrubber(builder =>
        {
            var scrubbed = IdempotencyKey().Replace(builder.ToString(), "\"idempotency_key\":\"{key}\"");
            builder.Clear().Append(scrubbed);
        });
    }

    [GeneratedRegex(@"""idempotency_key"":""[0-9a-f-]{36}""")]
    private static partial Regex IdempotencyKey();
}
