namespace Devlead.Rex.Client.Api.Protocol;

/// <summary>
/// data.connect: gets a single-use ticket for a data connection to one of a block's data sources, such as a tunnel's
/// conn: stream. The connection must be attached to the session with session.attach.
/// </summary>
/// <param name="SessionId">The session that holds the block.</param>
/// <param name="BlockId">The block that provides the data.</param>
/// <param name="DataRefId">Which data source to open, such as conn: and a name for a tunnel's connection.</param>
/// <param name="Subprotocol">The subprotocol the data connection uses; the ticket works only with it.</param>
public sealed record DataConnectRequest(string SessionId, string BlockId, string DataRefId, string? Subprotocol)
    : IRexRequest<DataConnectResponse>
{
    public const string MethodName = "data.connect";

    string IRexRequest<DataConnectResponse>.Method => MethodName;
}
