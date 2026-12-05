using Devlead.Rex.Client.Processes;

namespace Devlead.Rex.Client.Tests.Unit.Processes;

public class ExecutableResolverTests
{
    [Test]
    public async Task Resolve_Keeps_Paths_Extensions_And_Unknown_Commands()
    {
        // Given
        string[] commands = ["/usr/bin/rex", @"C:\tools\rex.exe", "rex.com", "./rex", "not-a-command-on-any-path"];

        // When
        var resolved = commands.Select(command => $"{command} => {ExecutableResolver.Resolve(command)}");

        // Then
        await Verify(resolved);
    }
}
