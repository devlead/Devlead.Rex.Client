using System.Net.WebSockets;

namespace Devlead.Rex.Client.Api.Data;

/// <summary>
/// How a data stream ended. For an fs block copy, only <see cref="Ok"/> means the files are in place.
/// </summary>
public closed record RexStreamEnd
{
    /// <summary>The close status that ends a stream with policy, as the rex CLI receives it.</summary>
    public const int PolicyStatus = 4006;

    /// <summary>The stream ended with ok: everything was sent, or the files are in place.</summary>
    public sealed record Ok : RexStreamEnd;

    /// <summary>The stream ended with another code.</summary>
    /// <param name="Status">The WebSocket close status, such as 4006.</param>
    /// <param name="Reason">The close reason the server gave, such as "data stream broke a rule".</param>
    public sealed record Failed(int Status, string Reason) : RexStreamEnd
    {
        /// <summary>
        /// The code's name where it's known: policy for a malformed tar, a path the block won't write, or a file where a
        /// directory is or the reverse.
        /// </summary>
        public string? Code => Status == PolicyStatus ? "policy" : null;
    }

    /// <summary>The connection dropped before the stream ended.</summary>
    public sealed record Lost(string Error) : RexStreamEnd;

    /// <summary>What it means, for messages.</summary>
    public string Description => this switch
    {
        Ok => "ok",
        Failed { Code: { } code } failed => $"{code} ({failed.Status}: {failed.Reason})",
        Failed failed => $"{failed.Status}: {failed.Reason}",
        Lost lost => $"connection lost: {lost.Error}",
    };

    internal static RexStreamEnd FromClose(WebSocketCloseStatus? status, string? reason)
        => status switch
        {
            WebSocketCloseStatus.NormalClosure => new Ok(),
            { } other => new Failed((int)other, reason ?? string.Empty),
            null => new Lost("the server closed without a status"),
        };
}
