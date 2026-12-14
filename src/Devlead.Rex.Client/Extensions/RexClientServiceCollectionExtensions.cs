using Devlead.Rex.Client.Api;
using Devlead.Rex.Client.Cli;
using Devlead.Rex.Client.Files;
using Devlead.Rex.Client.Forwarding;
using Devlead.Rex.Client.Terminal;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Devlead.Rex.Client.Extensions;

/// <summary>
/// Registers everything an app needs to talk to Rex.
/// </summary>
public static class RexClientServiceCollectionExtensions
{
    extension(IServiceCollection services)
    {
        /// <summary>
        /// Adds <see cref="IRexClientFactory"/> with its API and CLI transports, <see cref="IRexFileCopier"/> for copying files
        /// to and from Rex hosts, <see cref="IRexPortForwarder"/> for forwarding ports and sockets through them, the process's <see cref="RexEnvironment"/>, and the OSC 7501 / 7577 reporters for the console. Services already registered, such as test fakes, are kept.
        /// </summary>
        /// <param name="appName">The program's name in status reports, such as cargo: up to 32 letters, digits and _.+- characters.</param>
        /// <param name="configure">
        /// Sets how the clients connect, such as <see cref="RexClientOptions.Revision"/>. Options already registered are kept.
        /// </param>
        public IServiceCollection AddRexClient(string appName, Action<RexClientOptions>? configure = null)
        {
            services.TryAddSingleton(_ =>
            {
                var options = new RexClientOptions();
                configure?.Invoke(options);
                return options;
            });
            services.TryAddSingleton(_ => RexEnvironment.FromProcess());
            services.TryAddSingleton<IRexStreamConnector, RexStreamConnector>();
            services.TryAddSingleton<IRexCliRunner, RexCliRunner>();
            services.TryAddSingleton<RexCliClient>();
            services.TryAddSingleton<IRexClientFactory, RexClientFactory>();
            services.TryAddSingleton<RexHostResolver>();
            services.TryAddSingleton<RexApiFileCopier>();
            services.TryAddSingleton<RexCliFileCopier>();
            services.TryAddSingleton<IRexFileCopier, RexFileCopier>();
            services.TryAddSingleton(TimeProvider.System);
            services.TryAddSingleton<IRexPortForwarder, RexApiPortForwarder>();
            services.TryAddSingleton(_ => ProgramStatusReporter.ForConsole(appName));
            services.TryAddSingleton(_ => ProgramResumeReporter.ForConsole());
            return services;
        }
    }
}
