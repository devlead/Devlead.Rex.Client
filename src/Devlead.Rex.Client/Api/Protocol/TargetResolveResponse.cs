namespace Devlead.Rex.Client.Api.Protocol;

/// <summary>The answer to <see cref="TargetResolveRequest"/>, one result per query.</summary>
public sealed record TargetResolveResponse(IReadOnlyList<TargetResolveResponse.Result> Results)
{
    public const string Resolved = "resolved";

    /// <param name="Status">resolved when the query matched one thing.</param>
    /// <param name="Target">What it matched.</param>
    public sealed record Result(string Status, Target? Target);

    public sealed record Target(string? SessionId);
}
