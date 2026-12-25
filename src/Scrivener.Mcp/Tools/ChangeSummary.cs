using Scrivener.Core.Writing;

namespace Scrivener.Mcp.Tools;

public sealed record ChangeSummary(DateTimeOffset Time, string Tool, string Document, string Field, string? Before, string? After, string? Reminder = null)
{
    public static ChangeSummary From(ChangeEntry e) => new(e.Time, e.Tool, e.Document, e.Field, e.Before, e.After);
}