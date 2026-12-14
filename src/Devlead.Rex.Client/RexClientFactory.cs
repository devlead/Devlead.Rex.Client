using Devlead.Rex.Client.Api;
using Devlead.Rex.Client.Cli;

namespace Devlead.Rex.Client;

/// <summary>
/// Picks how to reach Rex: in-process over its named pipe or Unix socket when possible, otherwise through the rex CLI.
/// </summary>
public sealed partial class RexClientFactory(
    RexEnvironment environment,
    IRexStreamConnector connector,
    RexCliClient cli,
    ILoggerFactory loggerFactory,
    ILogger<RexClientFactory> logger,
    RexClientOptions? options = null) : IRexClientFactory
{
    public async Task<IRexClient> CreateAsync(bool forceCli, CancellationToken cancellationToken)
    {
        if (forceCli || !RexEndpoint.TryParse(environment.Server, out var endpoint))
        {
            return cli;
        }

        try
        {
            var api = await RexApiClient.ConnectAsync(connector, endpoint, RexClientIdentity.Connect(options), cancellationToken);
            return new RexApiRexClient(api, cli, loggerFactory.CreateLogger<RexApiRexClient>());
        }
        catch (RexProtocolException ex)
        {
            LogApiUnavailable(ex);
            return cli;
        }
    }

    [LoggerMessage(Level = LogLevel.Debug, Message = "Rex API unavailable, using the rex CLI")]
    private partial void LogApiUnavailable(Exception exception);
}
