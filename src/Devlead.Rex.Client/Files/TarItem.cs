namespace Devlead.Rex.Client.Files;

/// <summary>One file, directory or link to put in a tar.</summary>
/// <param name="Source">What it is on this machine. A link named as a source is its final target.</param>
/// <param name="EntryName">Its name in the tar: relative, with forward slashes.</param>
internal sealed record TarItem(FileSystemInfo Source, string EntryName);
