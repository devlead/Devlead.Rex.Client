namespace Devlead.Rex.Client.Api;

/// <summary>
/// A Rex API call that the server answered with an error.
/// </summary>
public sealed class RexApiException(string method, string code, int status, string message)
    : Exception($"{method} failed ({status} {code}): {message}")
{
    public string Method { get; } = method;

    public string Code { get; } = code;

    public int Status { get; } = status;
}
