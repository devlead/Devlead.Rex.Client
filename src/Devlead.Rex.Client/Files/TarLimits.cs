namespace Devlead.Rex.Client.Files;

/// <summary>What download_begin said its tar holds. A tar that holds more is refused.</summary>
internal sealed record TarLimits(long Roots, long Entries, long Size);
