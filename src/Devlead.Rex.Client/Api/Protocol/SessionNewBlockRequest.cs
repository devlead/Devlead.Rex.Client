namespace Devlead.Rex.Client.Api.Protocol;

/// <summary>
/// session.new_block: creates a block without placing it in a window. A client attached to the session owns it.
/// </summary>
/// <param name="SessionId">The session the block runs in.</param>
/// <param name="Flavor">What kind of block to create, such as com.superlogical.fs.fs.</param>
/// <param name="Label">The label of the block.</param>
/// <param name="Options">Settings for the flavor's creator, such as the working_dir of an fs block.</param>
/// <param name="Host">
/// The host to run the block on, as the ID of a record from hosts.list, such as host:&lt;uuid&gt;. Null runs it on this
/// server. Either way it appears in this session. API revision 57.
/// </param>
public sealed record SessionNewBlockRequest(string SessionId, string Flavor, string? Label, JsonElement? Options, string? Host = null)
    : IRexRequest<SessionNewBlockResponse>
{
    public const string MethodName = "session.new_block";

    string IRexRequest<SessionNewBlockResponse>.Method => MethodName;
}
