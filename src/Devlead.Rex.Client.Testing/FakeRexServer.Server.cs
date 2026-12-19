namespace Devlead.Rex.Client.Testing;

public sealed partial class FakeRexServer
{
    /// <summary>The Rex version server.version and rex server status report.</summary>
    public string RexVersion { get; set; } = "1.1.0-preview.1";

    /// <summary>What server.status reports: <see cref="ApiRevision"/>, and the sessions session.list lists.</summary>
    public ServerStatusResponse Status()
    {
        lock (gate)
        {
            return new(
                ApiRevision,
                ApiMinRevision: ApiRevision >= 41 ? RexApiRevision.Oldest : null,
                Pid: 4242,
                InstanceId: "instance-fake",
                HostId: "host-fake",
                StartedAt: new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero),
                SessionCount: (ListsSession ? 1 : 0) + createdSessions.Count,
                Tailscale: new("off"),
                Listeners: [new("unix:///fake/rex/server.sock", "unix", "peer_credentials", Primary: true)],
                Plugins: ApiRevision >= RexApiFeature.PluginRestart.Revision && plugins.Count > 0 ? [.. plugins] : null,
                NetworkPlugins: ApiRevision >= RexApiFeature.PluginRestart.Revision && NetworkPlugins.Count > 0 ? [.. NetworkPlugins] : null,
                Pairing: ApiRevision >= RexApiFeature.PluginRestart.Revision ? Pairing : null,
                DevicePolicy: DevicePolicy);
        }
    }

    private JsonElement? ServerStatus() => Write(Status(), RexJsonContext.Default.ServerStatusResponse);

    private JsonElement? ServerVersion()
        => Write(new ServerVersionResponse(RexVersion, "fake", ApiRevision: ApiRevision), RexJsonContext.Default.ServerVersionResponse);
}
