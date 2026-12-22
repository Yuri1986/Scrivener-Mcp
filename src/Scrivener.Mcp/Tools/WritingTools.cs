using System.ComponentModel;
using ModelContextProtocol.Server;
using Scrivener.Core.Writing;
using Scrivener.Mcp.Hosting;

namespace Scrivener.Mcp.Tools;

/// <summary>Operacje zapisujące. Każda przechodzi przez <see cref="ProjectWriter"/>.</summary>
[McpServerToolType]
public sealed class WritingTools(ProjectSession session, ProjectWriter writer)
{
    [McpServerTool(Name = "undo_last_change", ReadOnly = false, Destructive = true, Idempotent = false, OpenWorld = false)]
    [Description("Cofa ostatnią zmianę zapisaną w projekcie przez ten serwer. Nie cofa zmian autora w Scrivenerze i odmawia, " +
        "gdy zmienione pliki są już nowsze. Kolejne wywołania cofają wcześniejsze zmiany.")]
    public ChangeSummary UndoLastChange() => session.Use(project => ChangeSummary.From(writer.UndoLast(project)));
}

public sealed record ChangeSummary(DateTimeOffset Time, string Tool, string Document, string Field, string? Before, string? After)
{
    public static ChangeSummary From(ChangeEntry e) => new(e.Time, e.Tool, e.Document, e.Field, e.Before, e.After);
}
