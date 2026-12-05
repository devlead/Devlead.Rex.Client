namespace Devlead.Rex.Client.Tests;

/// <summary>
/// Reports progress on the reporting thread, unlike <see cref="Progress{T}"/>, so a test sees every report once the call returns.
/// </summary>
public sealed class SyncProgress(Action<long> report) : IProgress<long>
{
    public void Report(long value) => report(value);
}
