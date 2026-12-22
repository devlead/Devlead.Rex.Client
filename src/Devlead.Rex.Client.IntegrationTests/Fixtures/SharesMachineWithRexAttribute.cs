namespace Devlead.Rex.Client.IntegrationTests;

/// <summary>
/// Skips a test that hands the server this machine's file paths or loopback ports when the server runs somewhere else,
/// such as in a container, as <see cref="LiveRex.IsolatedVariable"/> says.
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
public sealed class SharesMachineWithRexAttribute()
    : SkipAttribute($"The Rex server runs isolated ({LiveRex.IsolatedVariable}=1), so it can't see this machine's files or ports.")
{
    public override Task<bool> ShouldSkip(TestRegisteredContext context) => Task.FromResult(LiveRex.Isolated);
}
