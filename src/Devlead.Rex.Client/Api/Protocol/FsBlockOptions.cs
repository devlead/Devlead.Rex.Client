namespace Devlead.Rex.Client.Api.Protocol;

/// <summary>The options of an fs block.</summary>
/// <param name="WorkingDir">What relative paths are resolved against: absolute, or starting with ~. Defaults to home.</param>
public sealed record FsBlockOptions(string? WorkingDir)
{
    public const string Flavor = "com.superlogical.fs.fs";
}
