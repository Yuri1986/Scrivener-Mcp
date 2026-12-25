
using Scrivener.Core.Writing.Models;

namespace Scrivener.Mcp.Tools.Models;

public sealed record PageWriteResult(string Status, string Id, string Document, IReadOnlyList<string>? CreatedFolders)
{
    public static PageWriteResult From(PageResult r) => new(
        r.Entry is null ? "no change: the page already had this content" : "written", r.Id, r.Document, r.CreatedFolders.Count > 0 ? r.CreatedFolders : null);
}