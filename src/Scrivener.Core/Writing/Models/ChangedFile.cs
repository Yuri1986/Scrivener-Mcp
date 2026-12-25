namespace Scrivener.Core.Writing.Models;

/// <summary>A file covered by a change and the SHA-256 hashes of its states; <c>null</c> = the file did not exist.</summary>
public sealed record ChangedFile(string Path, string? Before, string? After);