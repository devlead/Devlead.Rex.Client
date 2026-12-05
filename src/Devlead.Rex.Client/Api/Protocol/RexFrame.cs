namespace Devlead.Rex.Client.Api.Protocol;

/// <summary>
/// One WebSocket message of the control protocol, told apart by its type field.
/// </summary>
public closed record RexFrame
{
    /// <summary>The client's first message.</summary>
    /// <param name="Type">Always hello.</param>
    /// <param name="Client">Who's connecting.</param>
    /// <param name="ApiRevision">The protocol revision the client speaks.</param>
    /// <param name="ReconnectToken">The token the last welcome gave, to resume that client after a dropped connection.</param>
    public sealed record Hello(string Type, Hello.ClientInfo Client, int ApiRevision, string? ReconnectToken = null) : RexFrame
    {
        public const string TypeName = "hello";

        /// <param name="Kind">cli for programs like this one.</param>
        /// <param name="Platform">windows, macos, linux or freebsd.</param>
        /// <param name="Name">The program's name.</param>
        /// <param name="Version">The program's version.</param>
        /// <param name="Label">A name for the client; the rex CLI sends the machine's name, which tells its forwards apart.</param>
        public sealed record ClientInfo(string Kind, string Platform, string Name, string Version, string? Label = null);
    }

    /// <summary>The server's answer to <see cref="Hello"/>.</summary>
    /// <param name="Type">Always welcome.</param>
    /// <param name="ApiRevision">The protocol revision the server speaks.</param>
    /// <param name="Client">The ID the server gave the client.</param>
    public sealed record Welcome(string Type, int ApiRevision, Welcome.AssignedClient? Client) : RexFrame
    {
        public const string TypeName = "welcome";

        /// <param name="Id">The client's ID, the same as before when it was resumed.</param>
        /// <param name="ReconnectToken">The token to send in the next hello to resume this client. Each one works once.</param>
        /// <param name="Resumed">True when the hello's reconnect token resumed the earlier client.</param>
        public sealed record AssignedClient(string? Id, string? ReconnectToken = null, bool? Resumed = null);
    }

    /// <summary>A call to an API method.</summary>
    /// <param name="Type">Always request.</param>
    /// <param name="Id">Matches the response to the request.</param>
    /// <param name="Method">The API method.</param>
    /// <param name="Payload">The method's arguments.</param>
    public sealed record Request(string Type, string Id, string Method, JsonElement? Payload) : RexFrame
    {
        public const string TypeName = "request";
    }

    /// <summary>The answer to a <see cref="Request"/>, with either a payload or an error.</summary>
    /// <param name="Type">Always response.</param>
    /// <param name="Id">The request's ID.</param>
    /// <param name="Payload">The result, on success.</param>
    /// <param name="Error">What went wrong, on failure.</param>
    public sealed record Response(string Type, string Id, JsonElement? Payload, Response.ErrorInfo? Error) : RexFrame
    {
        public const string TypeName = "response";

        public sealed record ErrorInfo(string? Code, int Status, string? Message);
    }
}
