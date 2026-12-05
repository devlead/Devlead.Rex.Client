namespace Devlead.Rex.Client.Files;

/// <summary>
/// How <see cref="IRexFileCopier"/> copies.
/// </summary>
/// <param name="Host">
/// The server: a host's label from rex hosts, such as "Rex Angus", an address such as https://host.example.ts.net,
/// or null for the server this process runs under (REX_SERVER).
/// </param>
/// <param name="Recursive">Copy directories with everything in them. Without it a directory is an error.</param>
/// <param name="Session">The session, by ID or label, that holds the copy's block. Defaults to the server's first.</param>
/// <param name="Progress">Told how many bytes of the tar have gone across so far.</param>
/// <param name="ForceCli">Copy through the rex CLI even when the API can be reached.</param>
public sealed record RexCopyOptions(
    string? Host = null,
    bool Recursive = false,
    string? Session = null,
    IProgress<long>? Progress = null,
    bool ForceCli = false);
