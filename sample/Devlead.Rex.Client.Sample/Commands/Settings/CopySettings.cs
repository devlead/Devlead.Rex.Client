namespace Devlead.Rex.Client.Sample.Commands.Settings;

public sealed class CopySettings : ApiSettings
{
    [CommandArgument(0, "<paths>")]
    [Description("The files or folders to copy.")]
    public string[] Paths { get; set; } = [];

    [CommandOption("--to <path>")]
    [Description("Where to copy them.")]
    public string To { get; set; } = string.Empty;

    [CommandOption("-r|--recursive")]
    [Description("Copy folders with everything in them.")]
    public bool Recursive { get; set; }

    [CommandOption("--session <session>")]
    [Description("The session, by ID or label, that holds the copy. Defaults to the server's first.")]
    public string? Session { get; set; }

    [CommandOption("--cli")]
    [Description("Copy with rex cp, even when the Rex API can be reached.")]
    public bool ForceCli { get; set; }

    public override ValidationResult Validate()
        => string.IsNullOrWhiteSpace(To)
            ? ValidationResult.Error("--to is required.")
            : ValidationResult.Success();
}
