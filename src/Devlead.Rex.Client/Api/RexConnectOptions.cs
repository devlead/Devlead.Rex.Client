namespace Devlead.Rex.Client.Api;

/// <summary>
/// Who a <see cref="RexApiClient"/> says it is, and the client it resumes.
/// </summary>
/// <param name="ClientName">The program's name.</param>
/// <param name="ClientVersion">The program's version.</param>
/// <param name="Label">A name for the client. Long-lived clients send the machine's name, as the rex CLI does.</param>
/// <param name="ReconnectToken">
/// The <see cref="RexApiClient.ReconnectToken"/> of a client whose connection dropped. If the server still has it, the new
/// connection resumes it, with the same ID, attachments and blocks.
/// </param>
/// <param name="Revision">The API revisions to accept. Null means <see cref="RexApiRevision.Default"/>.</param>
public sealed record RexConnectOptions(
    string ClientName,
    string ClientVersion,
    string? Label = null,
    string? ReconnectToken = null,
    RexApiRevision? Revision = null);
