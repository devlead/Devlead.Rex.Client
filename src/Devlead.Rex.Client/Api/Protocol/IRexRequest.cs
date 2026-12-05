namespace Devlead.Rex.Client.Api.Protocol;

/// <summary>
/// A Rex control API request, answered with <typeparamref name="TResponse"/>.
/// </summary>
/// <remarks>Implement <see cref="Method"/> explicitly, so it isn't serialized into the payload.</remarks>
public interface IRexRequest<TResponse>
{
    /// <summary>The API method, such as session.new_split.</summary>
    string Method { get; }
}
