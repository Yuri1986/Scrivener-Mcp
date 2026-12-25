namespace Scrivener.Core.Writing.Models;

/// <summary>
/// Change of one file. The path uses <c>/</c> and is relative to the <c>.scriv</c> folder or, when it starts with
/// <see cref="IO.Services.WikiPaths.Prefix"/>, to the wiki directory.
/// <c>null</c> as content means that the file does not exist.
/// </summary>
public sealed record FileChange(string Path, byte[]? Before, byte[]? After);