namespace Devlead.Rex.Client.Api.Protocol;

/// <summary>target.resolve: looks up sessions, windows, blocks or clients by ID, label or position.</summary>
/// <param name="Kinds">What to look for, such as session.</param>
/// <param name="Queries">IDs or labels; an empty query asks for the default, such as the session holding the context block.</param>
/// <param name="Context">Where the lookup starts from, such as the pane the caller runs in.</param>
public sealed record TargetResolveRequest(
    IReadOnlyList<string> Kinds, IReadOnlyList<string> Queries, TargetResolveRequest.ResolveContext? Context = null)
    : IRexRequest<TargetResolveResponse>
{
    public const string MethodName = "target.resolve";

    string IRexRequest<TargetResolveResponse>.Method => MethodName;

    /// <param name="BlockId">A block whose session, window and so on are the defaults.</param>
    public sealed record ResolveContext(string? BlockId);
}
