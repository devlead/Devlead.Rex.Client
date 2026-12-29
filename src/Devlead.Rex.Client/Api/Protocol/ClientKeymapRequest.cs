namespace Devlead.Rex.Client.Api.Protocol;

/// <summary>
/// client.keymap with no arguments: the keymap the server resolves for a client that sends no bindings or actions of
/// its own, which is what rex keymap --json prints without --request. Every revision.
/// </summary>
public sealed record ClientKeymapRequest : IRexRequest<ClientKeymapResponse>
{
    public const string MethodName = "client.keymap";

    string IRexRequest<ClientKeymapResponse>.Method => MethodName;
}
