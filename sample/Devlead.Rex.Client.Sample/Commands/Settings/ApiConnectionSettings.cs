namespace Devlead.Rex.Client.Sample.Commands.Settings;

/// <summary>Settings for the commands that connect to the Rex API themselves, which choose the API revisions.</summary>
public sealed class ApiConnectionSettings : ApiSettings
{
    [CommandOption("--revision <revision>")]
    [Description("The API revisions to accept: negotiate (the default), one revision such as 31, or a range such as 31-41.")]
    public string? RevisionText { get; set; }

    /// <summary>The setting <see cref="RevisionText"/> names, once <see cref="Validate"/> has read it.</summary>
    public RexApiRevision Revision { get; private set; } = RexApiRevision.Default;

    public override ValidationResult Validate()
    {
        try
        {
            Revision = ParseRevision(RevisionText);
            return ValidationResult.Success();
        }
        catch (Exception ex) when (ex is FormatException or ArgumentOutOfRangeException)
        {
            return ValidationResult.Error(ex.Message);
        }
    }

    private static RexApiRevision ParseRevision(string? text)
        => text?.Trim().ToLowerInvariant() switch
        {
            null or "" or "negotiate" => new RexApiRevision.Negotiate(),
            var range when range.Split('-') is [var minimum, var maximum]
                => new RexApiRevision.Range(Number(minimum), Number(maximum)),
            var exact => new RexApiRevision.Exact(Number(exact)),
        };

    private static int Number(string text)
        => int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out var number)
            ? number
            : throw new FormatException($"\"{text}\" isn't a revision. Use negotiate, a revision such as 31, or a range such as 31-41.");
}
