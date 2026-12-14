using Devlead.Rex.Client.Api.Protocol;

namespace Devlead.Rex.Client.Api;

public sealed partial class RexApiClient
{
    /// <summary>The operating system, as the hello reports it.</summary>
    internal static string Platform
        => OperatingSystem.IsWindows() ? "windows"
            : OperatingSystem.IsMacOS() ? "macos"
            : OperatingSystem.IsFreeBSD() ? "freebsd"
            : "linux";

    private async Task HandshakeAsync(RexConnectOptions options, CancellationToken cancellationToken)
    {
        var revision = options.Revision ?? RexApiRevision.Default;
        await SendAsync(
            new RexFrame.Hello(
                RexFrame.Hello.TypeName,
                new RexFrame.Hello.ClientInfo("cli", Platform, options.ClientName, options.ClientVersion, options.Label),
                revision.Highest,
                options.ReconnectToken),
            RexJsonContext.Default.Hello,
            cancellationToken);

        using var message = await ReceiveAsync(cancellationToken)
            ?? throw new RexProtocolException("The Rex server closed the connection before its welcome.");

        if (TypeOf(message) != RexFrame.Welcome.TypeName)
        {
            throw new RexProtocolException($"Expected a welcome from the Rex server, got: {message.RootElement.GetRawText()}");
        }

        var welcome = message.RootElement.Deserialize(RexJsonContext.Default.Welcome)
            ?? throw new RexProtocolException("The Rex server's welcome is empty.");

        if (!revision.Accepts(welcome.ApiRevision))
        {
            throw new RexProtocolException(Mismatch(revision, welcome.ApiRevision));
        }

        Revision = revision;
        ServerApiRevision = welcome.ApiRevision;

        ClientId = welcome.Client?.Id;
        ReconnectToken = welcome.Client?.ReconnectToken;
        Resumed = welcome.Client?.Resumed is true;
        receiveLoop = ReceiveLoopAsync(disposed.Token);
    }

    /// <summary>Why a welcome's revision isn't accepted, and what to do about it.</summary>
    internal static string Mismatch(RexApiRevision revision, int answered)
    {
        var accepts = revision.Lowest == revision.Highest
            ? $"only revision {revision.Lowest}"
            : $"revisions {revision.Lowest} to {revision.Highest}";
        var advice = answered switch
        {
            < RexApiRevision.Oldest => $"This library needs a server on revision {RexApiRevision.Oldest} or newer, as Rex 1.0.1 speaks; update the server.",
            > RexApiRevision.Latest => "The server answered with a newer revision than the client asked for, which a Rex server shouldn't do.",
            _ when answered < revision.Lowest => $"The server is older than the setting allows: update it, or accept revision {answered} with RexApiRevision.Negotiate or a lower Range minimum.",
            _ => "The server answered with a newer revision than the client asked for, which a Rex server shouldn't do.",
        };
        return $"The Rex server answered with API revision {answered}, but this client is set to {revision}, which accepts {accepts}. {advice}";
    }
}
