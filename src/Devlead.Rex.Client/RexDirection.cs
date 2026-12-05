namespace Devlead.Rex.Client;

/// <summary>
/// How two blocks in a split sit next to each other.
/// </summary>
[JsonConverter(typeof(JsonStringEnumConverter<RexDirection>))]
public enum RexDirection
{
    /// <summary>Side by side.</summary>
    [JsonStringEnumMemberName("horizontal")]
    Horizontal,

    /// <summary>One above the other.</summary>
    [JsonStringEnumMemberName("vertical")]
    Vertical,
}
