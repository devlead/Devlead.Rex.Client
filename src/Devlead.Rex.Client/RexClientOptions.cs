using Devlead.Rex.Client.Api;

namespace Devlead.Rex.Client;

/// <summary>
/// How the clients that <see cref="Extensions.RexClientServiceCollectionExtensions"/> registers connect to Rex.
/// </summary>
public sealed class RexClientOptions
{
    /// <summary>The API revisions to accept: <see cref="RexApiRevision.Default"/> unless set.</summary>
    public RexApiRevision Revision { get; set; } = RexApiRevision.Default;
}
