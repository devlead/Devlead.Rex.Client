namespace Devlead.Rex.Client.Testing;

/// <summary>
/// A control API call a <see cref="FakeRexServer"/> answered, in the order it came.
/// </summary>
/// <param name="Method">The method, such as session.new_split.</param>
/// <param name="Payload">The request payload, as compact JSON.</param>
/// <param name="Error">The error code it answered with, if any.</param>
public sealed record FakeRexCall(string Method, string Payload, string? Error = null);
