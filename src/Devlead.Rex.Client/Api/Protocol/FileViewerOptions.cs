namespace Devlead.Rex.Client.Api.Protocol;

/// <summary>The options of a com.superlogical.viewer.file block.</summary>
/// <param name="Path">
/// The file or folder to show: an absolute path, or one starting with ~ for the home directory. Null leaves the block
/// empty until a file is dropped on it.
/// </param>
public sealed record FileViewerOptions(string? Path);
