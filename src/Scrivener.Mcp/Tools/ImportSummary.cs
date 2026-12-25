using Scrivener.Core.Writing;

namespace Scrivener.Mcp.Tools;

public sealed record ImportSummary(string Id, string Document, IReadOnlyList<string> CreatedFolders, IReadOnlyList<string> CreatedKeywords, string? Reminder = null)
{
    public static ImportSummary From(PageResult r) => new(r.Id, r.Document, r.CreatedFolders, r.CreatedKeywords);
}