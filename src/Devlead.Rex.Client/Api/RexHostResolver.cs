using Devlead.Rex.Client.Api.Protocol;

namespace Devlead.Rex.Client.Api;

/// <summary>
/// Turns a host, as rex -S takes it, into a server endpoint: the local server, a host's label, or an address.
/// </summary>
public sealed class RexHostResolver(RexEnvironment environment, IRexStreamConnector connector, RexClientOptions? options = null)
{
    /// <param name="host">Null or empty for the local server (REX_SERVER), a label from rex hosts, or an address.</param>
    /// <param name="cancellationToken">Cancels the lookup.</param>
    /// <exception cref="ArgumentException">No host has that label, and it isn't an address.</exception>
    /// <exception cref="RexProtocolException">
    /// The local server, which keeps the hosts, can't be reached, or the address is one this client can't connect to,
    /// such as a network plugin's foo://studio, which the rex CLI can.
    /// </exception>
    public async Task<RexEndpoint> ResolveAsync(string? host, CancellationToken cancellationToken)
    {
        if (string.IsNullOrEmpty(host))
        {
            return Local() ?? throw new RexProtocolException(
                $"There's no local Rex server to copy with: {RexEnvironment.ServerVariable} isn't a named pipe or Unix socket.");
        }

        // An address with a scheme can't be a label.
        if (host.Contains("://", StringComparison.Ordinal))
        {
            return RexEndpoint.TryParse(host, out var address)
                ? address
                : throw new RexProtocolException(
                    $"\"{host}\" isn't an address this client can connect to.{NetworkPluginHint([host])}");
        }

        if (Local() is { } local)
        {
            await using var api = await RexApiClient.ConnectAsync(connector, local, RexClientIdentity.Connect(options), cancellationToken);
            var hosts = await api.CallAsync(new HostsListRequest(), cancellationToken);

            if (hosts.Hosts?.FirstOrDefault(listed => string.Equals(listed.Label, host, StringComparison.OrdinalIgnoreCase)) is { } match)
            {
                foreach (var candidate in match.Endpoints ?? [])
                {
                    if (RexEndpoint.TryParse(candidate, out var endpoint))
                    {
                        return endpoint;
                    }
                }

                throw new RexProtocolException(
                    $"The Rex host \"{host}\" has no endpoint this client can connect to: {string.Join(", ", match.Endpoints ?? [])}.{NetworkPluginHint(match.Endpoints ?? [])}");
            }
        }

        // A bare name with a dot, such as a host's Tailscale name, is an address too.
        return RexEndpoint.TryParse(host, out var bare)
            ? bare
            : throw new ArgumentException($"No Rex host is named \"{host}\". Run rex hosts to see them.", nameof(host));
    }

    /// <summary>
    /// Addresses such as foo://studio go through a Rex network plugin, rex-net-foo, which only the rex CLI runs. The rex CLI
    /// can still reach them, so callers that fall back to it, such as <see cref="Files.RexFileCopier"/>, do.
    /// </summary>
    private static string NetworkPluginHint(IEnumerable<string> addresses)
        => addresses
            .Select(address => address.IndexOf("://", StringComparison.Ordinal) is > 0 and var end ? address[..end] : null)
            .FirstOrDefault(scheme => scheme is not null && !KnownSchemes.Contains(scheme)) is { } plugin
            ? $" A {plugin}:// address goes through the rex-net-{plugin} network plugin, which only the rex CLI can use."
            : string.Empty;

    private static readonly HashSet<string> KnownSchemes = new(["npipe", "unix", "tcp", "http", "https", "ws", "wss", "ssh"], StringComparer.OrdinalIgnoreCase);

    private RexEndpoint? Local()
        => RexEndpoint.TryParse(environment.Server, out var local) && local is not RexEndpoint.Https ? local : null;
}
