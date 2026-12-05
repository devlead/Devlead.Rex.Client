namespace Devlead.Rex.Client.Tests;

/// <summary>
/// Waits for something that happens on another task, such as a forwarder handling an event.
/// </summary>
public static class Eventually
{
    /// <exception cref="TimeoutException">It didn't happen within 15 seconds.</exception>
    public static async Task TrueAsync(Func<bool> condition, string what)
    {
        var deadline = DateTime.UtcNow.AddSeconds(15);
        while (!condition())
        {
            if (DateTime.UtcNow > deadline)
            {
                throw new TimeoutException($"Timed out waiting for {what}.");
            }

            await Task.Delay(20);
        }
    }
}
