namespace Devlead.Rex.Client.Testing;

/// <summary>
/// An error a <see cref="FakeRexServer"/> method answers with, as the real server's error response.
/// </summary>
public sealed class FakeRexException(string code, int status, string message) : Exception(message)
{
    public string Code { get; } = code;

    public int Status { get; } = status;

    /// <summary>The error for a missing session or block, worded as the rex CLI prints it.</summary>
    public static FakeRexException NotFound(string kind, string id) => new("not_found", 404, $"{kind} \"{id}\" not found");

    public static FakeRexException BadRequest(string message) => new("bad_request", 400, message);
}
