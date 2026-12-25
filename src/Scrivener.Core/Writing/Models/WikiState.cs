namespace Scrivener.Core.Writing.Models;

/// <summary>State of both sides after an exchange with the wiki. Later changes are compared with it.</summary>
/// <param name="Path">Article path relative to the wiki directory.</param>
/// <param name="Article">Article without the <c>scrivener:</c> block.</param>
/// <param name="Body">Document content as Markdown.</param>
/// <param name="Synopsis">Document synopsis.</param>
/// <param name="Keywords">Document keywords.</param>
/// <param name="Title">Document title.</param>
public sealed record WikiState(string Path, string Article, string Body, string Synopsis, IReadOnlyList<string> Keywords, string? Title = null);