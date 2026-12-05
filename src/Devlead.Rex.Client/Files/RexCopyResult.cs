namespace Devlead.Rex.Client.Files;

/// <summary>
/// What a copy moved. The counts are null when the rex CLI did the copy, because it doesn't report them.
/// </summary>
/// <param name="Roots">How many top-level files, directories and links were copied.</param>
/// <param name="Entries">How many files, directories and links were copied in all.</param>
/// <param name="Size">How many bytes of file content were copied.</param>
/// <param name="Destination">The destination as an absolute path, on the machine it's on.</param>
public sealed record RexCopyResult(long? Roots, long? Entries, long? Size, string? Destination);
