using System.ComponentModel;
using ModelContextProtocol.Server;
using Scrivener.Core.Writing;
using Scrivener.Mcp.Hosting;
using Scrivener.Wiki;

namespace Scrivener.Mcp.Tools;

/// <summary>Wymiana artykułów między wiki a projektem.</summary>
[McpServerToolType]
public sealed class WikiExchangeTools(ProjectSession session, WikiSession wiki, WikiExchange exchange)
{
    private const string Requirements = " Wymaga AllowWrites=true i projektu zamkniętego w Scrivenerze. Można cofnąć przez undo_last_change.";
    private const string DocumentDescription = "UUID, tytuł albo ścieżka w binderze";

    [McpServerTool(Name = "import_from_wiki", ReadOnly = false, Destructive = false, Idempotent = false, OpenWorld = false)]
    [Description("Tworzy w projekcie dokument z artykułu wiki (w folderze WikiFolderTitle) i wiąże go z artykułem. " +
        "Streszczenie staje się synopsą, a tagi keywordami. W artykule przybywa tylko blok scrivener we front-matter." + Requirements)]
    public ImportSummary Import(
        [Description("Ścieżka artykułu względem katalogu wiki, np. Postacie/Ala.md")] string wikiPath,
        [Description("Podfolder w folderze wiki w binderze: UUID, tytuł albo ścieżka. Nieznany tytuł tworzy podfolder")] string? parent = null) =>
        Use((project, store) => ImportSummary.From(exchange.Import(project, store, wikiPath, parent)));

    [McpServerTool(Name = "export_to_wiki", ReadOnly = false, Destructive = false, Idempotent = false, OpenWorld = false)]
    [Description("Tworzy nowy artykuł wiki z dokumentu spoza manuskryptu i wiąże go z dokumentem. Istniejącego artykułu nie nadpisuje." + Requirements)]
    public ExportResult Export(
        [Description(DocumentDescription)] string document,
        [Description("Ścieżka nowego artykułu; puste = tytuł dokumentu w głównym katalogu wiki")] string? wikiPath = null) =>
        Use((project, store) => exchange.Export(project, store, document, wikiPath));

    [McpServerTool(Name = "unlink", ReadOnly = false, Destructive = true, Idempotent = false, OpenWorld = false)]
    [Description("Usuwa powiązanie dokumentu z artykułem wiki. Treść zostaje po obu stronach." + Requirements)]
    public ExportResult Unlink([Description(DocumentDescription)] string document) =>
        Use((project, store) => exchange.Unlink(project, store, document));

    private T Use<T>(Func<Core.Project.ScrivenerProject, IWikiStore, T> operation) =>
        wiki.Use((store, _) => session.Use(project => operation(project, store)));
}

public sealed record ImportSummary(string Id, string Document, IReadOnlyList<string> CreatedFolders, IReadOnlyList<string> CreatedKeywords)
{
    public static ImportSummary From(PageResult r) => new(r.Id, r.Document, r.CreatedFolders, r.CreatedKeywords);
}
