namespace Devlead.Rex.Client.Api.Protocol;

/// <summary>
/// block.method: calls a block method by its short name, such as format, on any block that provides it. A full name,
/// such as com.superlogical.terminal.format, works only on blocks its creator made, so this is how to reach a terminal
/// in a plugin block. Used from API revision 57.
/// </summary>
/// <param name="SessionId">The session that holds the block.</param>
/// <param name="BlockId">The block to call the method on.</param>
/// <param name="Method">The block method's short name, such as format or input.</param>
/// <param name="Args">The block method's own arguments.</param>
public sealed record BlockMethodRequest<TResponse>(string SessionId, string BlockId, string Method, JsonElement Args)
    : IRexRequest<TResponse>
{
    public const string MethodName = "block.method";

    string IRexRequest<TResponse>.Method => MethodName;
}
