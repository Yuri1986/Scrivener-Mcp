namespace Scrivener.Core.Writing.Models;

/// <summary>The file of a wiki article in one change: what the server decided on, and what it writes.</summary>
/// <param name="Read">The file as the server read it; <c>null</c> when the article did not exist. A file that differs from it by the time of the write stops the change.</param>
/// <param name="Written">The new file.</param>
public sealed record ArticleFile(byte[]? Read, byte[] Written);