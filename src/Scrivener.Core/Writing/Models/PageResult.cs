namespace Scrivener.Core.Writing.Models;

/// <summary>Result of writing a page. <see cref="Entry"/> is <c>null</c> when the page already had this content.</summary>
public sealed record PageResult(string Id, string Document, ChangeEntry? Entry, IReadOnlyList<string> CreatedFolders)
{
    public IReadOnlyList<string> CreatedKeywords { get; init; } = [];
}