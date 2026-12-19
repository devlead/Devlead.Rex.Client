namespace Devlead.Rex.Client;

/// <summary>A kind of block the server can make, as rex block types lists it: Rex's own, and block plugins'.</summary>
/// <param name="Flavor">The full flavor name, for <see cref="RexLayout.Block"/>, such as com.superlogical.fs.browser.</param>
/// <param name="Title">The name to show a person, such as File browser.</param>
/// <param name="Description">What the block does.</param>
/// <param name="Creator">The creator that makes it, such as com.superlogical.fs or a plugin's name.</param>
/// <param name="Available">Whether the server can make it now. A crashed plugin's blocks can't be made until it restarts.</param>
/// <param name="Reason">Why it isn't available, such as plugin_crashed; null when it is. Show a value you don't know as it is.</param>
/// <param name="HasTerminal">
/// Whether it shows a terminal, which <see cref="IRexClient.SendInputAsync"/> and <see cref="IRexClient.CaptureAsync"/> reach.
/// </param>
/// <param name="OptionsSchema">A JSON Schema for the options it takes, or null if it takes none.</param>
public sealed record RexBlockType(
    string Flavor,
    string Title,
    string Description,
    string Creator,
    bool Available,
    string? Reason,
    bool HasTerminal,
    JsonElement? OptionsSchema)
{
    internal static IReadOnlyList<RexBlockType> From(Api.Protocol.BlockCreatorListResponse response)
        => [.. (response.Creators ?? []).SelectMany(creator => (creator.Flavors ?? []).Select(flavor => new RexBlockType(
            flavor.FullName,
            flavor.Title ?? flavor.Name ?? flavor.FullName,
            flavor.Description ?? string.Empty,
            creator.Name,
            creator.Availability is null,
            creator.Availability?.Reason,
            flavor.Ui?.Contains("terminal", StringComparer.Ordinal) ?? false,
            flavor.OptionsSchema)))];
}
