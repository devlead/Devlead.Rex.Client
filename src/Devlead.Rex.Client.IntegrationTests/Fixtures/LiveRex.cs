namespace Devlead.Rex.Client.IntegrationTests;

/// <summary>
/// The client's services, registered as an app registers them, for the Rex server of the terminal the tests run in.
/// </summary>
public static class LiveRex
{
    private static readonly Lazy<ServiceProvider> Provider = new(() => new ServiceCollection()
        .AddSingleton<ILoggerFactory>(NullLoggerFactory.Instance)
        .AddSingleton(typeof(ILogger<>), typeof(Logger<>))
        .AddRexClient(appName: "rexclient-it")
        .BuildServiceProvider());

    /// <summary>
    /// Set to 1 when the server runs apart from this machine, such as in a container: it can't see this machine's files
    /// or loopback ports, and runs Linux or macOS whatever this machine runs.
    /// </summary>
    public const string IsolatedVariable = "REX_TEST_ISOLATED";

    /// <summary>Whether <see cref="IsolatedVariable"/> says the server runs apart from this machine.</summary>
    public static bool Isolated => Environment.GetEnvironmentVariable(IsolatedVariable) == "1";

    /// <summary>This terminal's pane.</summary>
    public static string Block => RexEnvironment.FromProcess().Block
        ?? throw new InvalidOperationException($"{RexEnvironment.BlockVariable} isn't set.");

    public static T Get<T>() where T : notnull => Provider.Value.GetRequiredService<T>();

    /// <summary>A label no earlier run used, so leftovers can't be mistaken for this run's blocks.</summary>
    public static string UniqueLabel(string prefix) => $"{prefix}-{Guid.NewGuid():N}"[..(prefix.Length + 9)];

    /// <summary>Polls <paramref name="check"/> until it holds, for up to ten seconds.</summary>
    public static async Task<bool> EventuallyAsync(Func<Task<bool>> check)
    {
        var deadline = DateTime.UtcNow.AddSeconds(10);
        while (!await check())
        {
            if (DateTime.UtcNow > deadline)
            {
                return false;
            }

            await Task.Delay(200);
        }

        return true;
    }
}
