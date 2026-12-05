namespace Devlead.Rex.Client.Files;

/// <summary>What an upload's tar will hold, counted before it's written, as upload_begin needs.</summary>
/// <param name="Items">The entries in order, each directory before what it holds.</param>
/// <param name="Roots">How many top-level entries.</param>
/// <param name="Entries">How many entries in all.</param>
/// <param name="Size">How many bytes of file content.</param>
internal sealed record TarPlan(IReadOnlyList<TarItem> Items, long Roots, long Entries, long Size);
