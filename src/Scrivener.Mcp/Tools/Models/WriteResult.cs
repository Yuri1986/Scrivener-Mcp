
using Scrivener.Core.Writing.Models;

namespace Scrivener.Mcp.Tools.Models;

public sealed record WriteResult(string Status, string Document, string Field, string Before, string After, IReadOnlyList<string>? CreatedKeywords,
    string? Reminder = null)
{
    public static WriteResult From(EditResult r) => new(
        r.Entry is null ? "no change: the document already had this value" : "written",
        r.Document, r.Field, r.Before, r.After, r.CreatedKeywords.Count > 0 ? r.CreatedKeywords : null);
}