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
        await SendAsync(
            new RexFrame.Hello(
                RexFrame.Hello.TypeName,
                new RexFrame.Hello.ClientInfo("cli", Platform, options.ClientName, options.ClientVersion, options.Label),
                ApiRevision,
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

        if (welcome.ApiRevision != ApiRevision)
        {
            throw new RexProtocolException($"The Rex server uses API revision {welcome.ApiRevision}; this client speaks {ApiRevision}.");
        }

        ClientId = welcome.Client?.Id;
        ReconnectToken = welcome.Client?.ReconnectToken;
        Resumed = welcome.Client?.Resumed is true;
        receiveLoop = ReceiveLoopAsync(disposed.Token);
    }
}
