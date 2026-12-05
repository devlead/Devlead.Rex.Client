namespace Devlead.Rex.Client.Api.Protocol;

/// <summary>The answer to <see cref="ZoomBlockRequest"/>.</summary>
/// <param name="BlockId">The block.</param>
/// <param name="Zoomed">Whether it fills its window now.</param>
public sealed record ZoomBlockResponse(string BlockId, bool Zoomed);
