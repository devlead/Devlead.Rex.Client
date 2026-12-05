using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

/// <summary>
/// The client's services, talking to an in-memory <see cref="FakeRexServer"/>.
/// </summary>
public static partial class ServiceProviderFixture
{
    static partial void InitServiceProvider(IServiceCollection services)
        => services
            .AddSingleton<ILoggerFactory>(NullLoggerFactory.Instance)
            .AddSingleton(typeof(ILogger<>), typeof(NullLogger<>))
            .AddRexClient(appName: "rexclient-tests")
            .AddSingleton(new ProgramStatusReporter(null, "rexclient-tests"))
            .AddSingleton(new ProgramResumeReporter(null, null))
            .AddFakeRexServer();
}
