namespace Devlead.Rex.Client;

/// <summary>
/// Creates the <see cref="IRexClient"/> an app talks to Rex through.
/// </summary>
public interface IRexClientFactory
{
    /// <param name="forceCli">Use the rex CLI even when the in-process API is available.</param>
    /// <param name="cancellationToken">Cancels connecting.</param>
    Task<IRexClient> CreateAsync(bool forceCli, CancellationToken cancellationToken);
}
