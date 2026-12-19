namespace Devlead.Rex.Client;

/// <summary>A block plugin of the Rex server, in <see cref="RexServerStatus.Plugins"/>, as rex server status lists it.</summary>
/// <param name="Name">The plugin's name, as rex.plugin declares it in init.lua. <see cref="IRexClient.RestartPluginAsync"/> takes it.</param>
/// <param name="Running">Whether it runs and can make blocks.</param>
/// <param name="State">Null while it runs; otherwise starting or unavailable. Show a value you don't know as it is.</param>
/// <param name="Reason">Why it isn't running, such as plugin_crashed; null while it runs.</param>
/// <param name="Pid">Its process ID, while a process runs.</param>
/// <param name="Version">The version it reported when it last started.</param>
/// <param name="Restarts">How many times the server started it again after its first start.</param>
/// <param name="LastError">Its most recent problem, such as a crash, kept after it runs again; null if nothing went wrong.</param>
public sealed record RexPluginStatus(
    string Name,
    bool Running,
    string? State,
    string? Reason,
    int? Pid,
    string? Version,
    int Restarts,
    string? LastError);
