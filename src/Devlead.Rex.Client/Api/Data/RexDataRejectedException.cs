namespace Devlead.Rex.Client.Api.Data;

/// <summary>
/// The server answered a data connection's HELLO with a REJECT.
/// </summary>
public sealed class RexDataRejectedException(byte reason)
    : Exception($"The Rex server refused the data stream: {Describe(reason)} (reason 0x{reason:x2}).")
{
    /// <summary>The REJECT reason byte, such as 0x01 for a ticket that's unknown, expired or used.</summary>
    public byte Reason { get; } = reason;

    private static string Describe(byte reason) => reason switch
    {
        0x01 => "the ticket is unknown, expired, already used or someone else's",
        0x02 => "this client already has a connection to that stream",
        0x03 => "the stream isn't available",
        0x04 => "opening it would pass a limit",
        0x05 => "the handshake was malformed or late",
        0x06 => "the server failed",
        0x07 => "the ticket was issued for another subprotocol",
        _ => "an unknown reason",
    };
}
