using Devlead.Rex.Client.Api.Protocol;

namespace Devlead.Rex.Client;

/// <summary>What <see cref="IRexClient.GetKeymapAsync"/> reads: what each key does, as the server resolves it.</summary>
/// <param name="Bindings">
/// The bindings, with the top of each key's stack first, the order a client tries them in. Block-type bindings come
/// first, as they win over any other binding of the same key.
/// </param>
/// <param name="Actions">The actions a binding can name: the configuration file's, then every block type's.</param>
/// <param name="Modes">The modes the bindings use, such as resize.</param>
/// <param name="Diagnostics">The problems found while merging the bindings, such as an action no one offers.</param>
/// <param name="ConfigPath">The configuration file, usually init.lua; null when the server doesn't say.</param>
/// <param name="ConfigExists">Whether the configuration file exists.</param>
/// <param name="ConfigGeneration">How many times the server has loaded the configuration file, failed loads included.</param>
public sealed record RexKeymap(
    IReadOnlyList<RexKeyBinding> Bindings,
    IReadOnlyList<RexKeyAction> Actions,
    IReadOnlyList<RexKeyMode> Modes,
    IReadOnlyList<RexConfigDiagnostic> Diagnostics,
    string? ConfigPath,
    bool ConfigExists,
    long ConfigGeneration)
{
    internal static RexKeymap From(ClientKeymapResponse response)
        => new(
            [.. (response.Bindings ?? [])
                .Where(binding => binding.Action is { Length: > 0 })
                .Select(binding => new RexKeyBinding(
                    binding.Keys ?? [], binding.Action!, binding.Args, binding.Source, binding.Mode, binding.BlockType))],
            [.. (response.Actions ?? [])
                .Where(action => action.Name is { Length: > 0 })
                .Select(action => new RexKeyAction(
                    action.Name!,
                    action.Kind,
                    action.Title,
                    action.Description,
                    action.Category,
                    [.. (action.Keys ?? [])
                        .Where(key => key.Key is { Length: > 0 })
                        .Select(key => new RexActionKey(key.Key!, key.Title ?? action.Title, key.Args))]))],
            [.. (response.Modes ?? []).Where(mode => mode.Name is { Length: > 0 }).Select(mode => new RexKeyMode(mode.Name!, mode.Exclusive))],
            [.. (response.Diagnostics ?? []).Select(diagnostic => new RexConfigDiagnostic(
                diagnostic.Severity, diagnostic.Message, diagnostic.Source, diagnostic.Action, diagnostic.Key, diagnostic.Mode))],
            response.Config?.Path,
            response.Config?.Exists ?? false,
            response.Config?.Generation ?? 0);
}
