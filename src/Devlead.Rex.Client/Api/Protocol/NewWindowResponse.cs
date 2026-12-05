namespace Devlead.Rex.Client.Api.Protocol;

/// <summary>What <see cref="NewWindowRequest"/> opened.</summary>
/// <param name="WindowId">The new window.</param>
/// <param name="BlockIds">Its blocks, in layout order.</param>
public sealed record NewWindowResponse(string WindowId, IReadOnlyList<string> BlockIds);
