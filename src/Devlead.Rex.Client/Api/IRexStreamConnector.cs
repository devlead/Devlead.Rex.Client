namespace Devlead.Rex.Client.Api;

/// <summary>
/// Opens the byte stream to a Rex server that <see cref="RexApiClient"/> speaks its protocol over.
/// </summary>
public interface IRexStreamConnector
{
    /// <exception cref="RexProtocolException">The endpoint isn't supported on this platform.</exception>
    ValueTask<Stream> ConnectAsync(RexEndpoint endpoint, CancellationToken cancellationToken);
}
