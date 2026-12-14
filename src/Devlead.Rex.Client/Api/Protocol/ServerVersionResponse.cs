namespace Devlead.Rex.Client.Api.Protocol;

/// <summary>The answer to <see cref="ServerVersionRequest"/>.</summary>
/// <param name="RexVersion">Such as 1.0.1.</param>
/// <param name="Platform">Such as linux_amd64 or windows_amd64.</param>
/// <param name="Commit">The commit it was built from.</param>
/// <param name="BuiltAt">When it was built.</param>
/// <param name="Dirty">Whether it was built from a tree with changes.</param>
/// <param name="ApiRevision">The newest API revision the server speaks.</param>
public sealed record ServerVersionResponse(
    string RexVersion,
    string? Platform = null,
    string? Commit = null,
    DateTimeOffset? BuiltAt = null,
    bool Dirty = false,
    int? ApiRevision = null);
