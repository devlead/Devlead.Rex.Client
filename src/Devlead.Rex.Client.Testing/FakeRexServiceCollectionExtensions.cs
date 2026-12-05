using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Devlead.Rex.Client.Testing;

/// <summary>
/// Points the services <c>AddRexClient</c> registers at an in-memory <see cref="FakeRexServer"/>.
/// Call before or after <c>AddRexClient</c>: these replace what's there, and <c>AddRexClient</c> keeps what's there.
/// </summary>
public static class FakeRexServiceCollectionExtensions
{
    extension(IServiceCollection services)
    {
        /// <summary>
        /// Uses the real API and CLI clients, talking to a <see cref="FakeRexServer"/> through
        /// <see cref="FakeRexStreamConnector"/> and <see cref="FakeRexCliRunner"/>. The app runs in its host pane, and
        /// <c>IRexFileCopier</c> copies to and from the server's <see cref="FakeRexServer.FileSystem"/>.
        /// </summary>
        public IServiceCollection AddFakeRexServer(Action<FakeRexServer>? configure = null)
        {
            var server = new FakeRexServer();
            configure?.Invoke(server);
            return services.AddFakeRexServer(server);
        }

        /// <summary>
        /// Like the overload that creates the server, but with a server another app may share, such as a
        /// second run of a forwarder on the same machine. Each app gets its own <see cref="FakeRexStreamConnector"/>.
        /// </summary>
        public IServiceCollection AddFakeRexServer(FakeRexServer server)
        {
            var cliRunner = new FakeRexCliRunner(server);
            services.Replace(ServiceDescriptor.Singleton(server));
            services.Replace(ServiceDescriptor.Singleton(cliRunner));
            services.Replace(ServiceDescriptor.Singleton<IRexCliRunner>(cliRunner));
            var connector = new FakeRexStreamConnector(server);
            services.Replace(ServiceDescriptor.Singleton(connector));
            services.Replace(ServiceDescriptor.Singleton<IRexStreamConnector>(connector));
            services.Replace(ServiceDescriptor.Singleton(new RexEnvironment(server.HostBlock, FakeRexServer.Endpoint)));
            return services;
        }

        /// <summary>
        /// Like AddFakeRexServer, but the factory hands out <see cref="FakeRexClient"/>s,
        /// for tests that don't care how the app reaches Rex.
        /// </summary>
        public IServiceCollection AddFakeRexClient(Action<FakeRexServer>? configure = null)
        {
            services.AddFakeRexServer(configure);
            services.Replace(ServiceDescriptor.Singleton<IRexClientFactory, FakeRexClientFactory>());
            return services;
        }
    }
}
