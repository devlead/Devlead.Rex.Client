namespace Devlead.Rex.Client.IntegrationTests;

/// <summary>
/// Skips a test outside a Rex terminal, so a run anywhere else passes without touching a server.
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
public sealed class RequiresRexAttribute() : SkipAttribute($"Needs a Rex terminal: {RexEnvironment.ServerVariable} and {RexEnvironment.BlockVariable} aren't both set.")
{
    public override Task<bool> ShouldSkip(TestRegisteredContext context)
        => Task.FromResult(RexEnvironment.FromProcess() is not { Block: not null, Server: not null });
}
