namespace Devlead.Rex.Client.Sample.Extensions;

/// <summary>
/// Registers the sample's own services, next to the ones <c>AddRexClient</c> registers.
/// </summary>
public static class SampleServiceCollectionExtensions
{
    extension(IServiceCollection services)
    {
        public IServiceCollection AddSample()
        {
            services.TryAddSingleton(_ => AnsiConsole.Console);
            services.TryAddSingleton<ConsoleCancellation>();
            services.TryAddSingleton<RexApiConnection>();
            return services;
        }
    }
}
