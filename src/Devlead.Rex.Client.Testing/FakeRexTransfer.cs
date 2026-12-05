namespace Devlead.Rex.Client.Testing;

/// <summary>
/// A data stream a <see cref="FakeRexServer"/> served, in the order it ended.
/// </summary>
/// <param name="Kind">upload or download.</param>
/// <param name="Path">Where an upload went, or what a download sent.</param>
/// <param name="Status">The close status it ended with: 1000 for ok, 4006 for policy.</param>
/// <param name="Problem">Why it didn't end with ok, in more words than the close reason the client gets.</param>
public sealed record FakeRexTransfer(string Kind, string Path, int Status, string? Problem = null);
