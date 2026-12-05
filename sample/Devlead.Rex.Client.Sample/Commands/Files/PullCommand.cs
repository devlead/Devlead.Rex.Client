namespace Devlead.Rex.Client.Sample.Commands.Files;

/// <summary>
/// Copies files from a Rex host with <see cref="IRexFileCopier.CopyFromAsync"/>: through the API, or rex cp.
/// </summary>
public sealed class PullCommand(IAnsiConsole console, IRexFileCopier copier) : AsyncCommand<CopySettings>
{
    public override async Task<int> ExecuteAsync(CommandContext context, CopySettings settings, CancellationToken cancellationToken)
    {
        var result = await console.Status().StartAsync("Copying...", async status =>
        {
            var progress = new Progress<long>(bytes => status.Status(string.Create(CultureInfo.InvariantCulture, $"Copying... {bytes:N0} bytes")));
            var options = new RexCopyOptions(settings.Host, settings.Recursive, settings.Session, progress, settings.ForceCli);
            return await copier.CopyFromAsync(settings.Paths, settings.To, options, cancellationToken);
        });

        var table = new Table().AddColumns("Copied", "Value");
        table.AddRow("Roots", Format(result.Roots));
        table.AddRow("Entries", Format(result.Entries));
        table.AddRow("Bytes", Format(result.Size));
        table.AddRow("Destination", Markup.Escape(result.Destination ?? settings.To));
        console.Write(table);
        return 0;

        static string Format(long? value) => value?.ToString("N0", CultureInfo.InvariantCulture) ?? "-";
    }
}
