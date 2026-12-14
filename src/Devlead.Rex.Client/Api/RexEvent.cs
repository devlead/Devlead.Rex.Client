namespace Devlead.Rex.Client.Api;

/// <summary>
/// An event the server sent on the control connection without being asked, such as a closed block or a tunnel's
/// connection_requested. Payloads are copies, so they stay valid after the handler returns.
/// </summary>
/// <remarks>
/// On the wire: {type: event, seq, payload: {type, payload}}. An event from a session comes as session_event
/// {session_id, event: {type, payload}}, and a block's own event as a session event of type block_event
/// {block_id, creator_name, name, payload}.
/// </remarks>
public closed record RexEvent
{
    /// <summary>The event's position on the connection, counting from 1 without gaps.</summary>
    public required long Seq { get; init; }

    /// <summary>An event about the whole server or account, such as hosts_changed.</summary>
    /// <param name="Type">The event's name.</param>
    /// <param name="Payload">The event's fields.</param>
    public sealed record Server(string Type, JsonElement Payload) : RexEvent;

    /// <summary>An event in a session, such as block_closed.</summary>
    /// <param name="SessionId">The session it happened in.</param>
    /// <param name="Type">The event's name.</param>
    /// <param name="Payload">The event's fields.</param>
    public sealed record Session(string SessionId, string Type, JsonElement Payload) : RexEvent
    {
        public const string BlockClosed = "block_closed";
        public const string BlockOwnerChanged = "block_owner_changed";
        public const string SessionDestroyed = "session_destroyed";

        /// <summary>The block a block event, such as <see cref="BlockClosed"/>, is about. Null for other events.</summary>
        public string? BlockId => TryGetString(Payload, "block_id", out var blockId) ? blockId : null;

        /// <summary>
        /// Why a <see cref="BlockClosed"/> block closed, such as request when a client closed it. Servers before API
        /// revision 41 don't say, so it's null there, as it is for other events.
        /// </summary>
        public string? BlockClosedReason
            => Type == BlockClosed && TryGetString(Payload, "reason", out var reason) ? reason : null;
    }

    /// <summary>An event a block sent, such as a tunnel's connection_requested.</summary>
    /// <param name="SessionId">The session the block is in.</param>
    /// <param name="BlockId">The block that sent it.</param>
    /// <param name="CreatorName">The block's creator, such as com.superlogical.tunnel.</param>
    /// <param name="Name">The event's name, as the creator lists it.</param>
    /// <param name="Payload">The event's fields.</param>
    public sealed record Block(string SessionId, string BlockId, string CreatorName, string Name, JsonElement Payload) : RexEvent;

    /// <summary>Reads an event message, or returns null for one that isn't an event or is malformed.</summary>
    internal static RexEvent? Parse(JsonElement message)
    {
        if (!message.TryGetProperty("payload", out var outer)
            || !TryGetString(outer, "type", out var type)
            || !outer.TryGetProperty("payload", out var payload))
        {
            return null;
        }

        var seq = message.TryGetProperty("seq", out var number) && number.TryGetInt64(out var value) ? value : 0;

        if (type != "session_event")
        {
            return new Server(type, payload.Clone()) { Seq = seq };
        }

        if (!TryGetString(payload, "session_id", out var sessionId)
            || !payload.TryGetProperty("event", out var inner)
            || !TryGetString(inner, "type", out var innerType))
        {
            return null;
        }

        var fields = inner.TryGetProperty("payload", out var innerPayload) ? innerPayload.Clone() : default;

        return innerType == "block_event"
            && TryGetString(fields, "block_id", out var blockId)
            && TryGetString(fields, "name", out var name)
                ? new Block(
                    sessionId,
                    blockId,
                    TryGetString(fields, "creator_name", out var creator) ? creator : string.Empty,
                    name,
                    fields.TryGetProperty("payload", out var blockPayload) ? blockPayload : default)
                { Seq = seq }
                : new Session(sessionId, innerType, fields) { Seq = seq };
    }

    private static bool TryGetString(JsonElement element, string name, out string value)
    {
        value = element.ValueKind == JsonValueKind.Object && element.TryGetProperty(name, out var property)
            && property.ValueKind == JsonValueKind.String
                ? property.GetString()!
                : string.Empty;
        return value.Length > 0;
    }
}
