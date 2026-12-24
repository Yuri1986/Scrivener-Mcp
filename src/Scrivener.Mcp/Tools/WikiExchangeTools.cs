using System.ComponentModel;
using System.Text;
using Microsoft.Extensions.Options;
using ModelContextProtocol.Server;
using Scrivener.Core;
using Scrivener.Core.Configuration;
using Scrivener.Core.Writing;
using Scrivener.Mcp.Hosting;
using Scrivener.Wiki;

namespace Scrivener.Mcp.Tools;

/// <summary>Wymiana artykułów między wiki a projektem.</summary>
[McpServerToolType]
public sealed class WikiExchangeTools(ProjectSession session, WikiSession wiki, WikiExchange exchange, WikiSync sync, WikiReminder reminder, IOptions<ServerOptions> options)
{
    private const string Requirements = " Wymaga AllowWrites=true i projektu zamkniętego w Scrivenerze. Można cofnąć przez undo_last_change.";
    private const string DocumentDescription = "UUID, tytuł albo ścieżka w binderze";

    [McpServerTool(Name = "import_from_wiki", ReadOnly = false, Destructive = false, Idempotent = false, OpenWorld = false)]
    [Description("Tworzy w projekcie dokument z artykułu wiki (w folderze WikiFolderTitle) i wiąże go z artykułem. " +
        "Streszczenie staje się synopsą, a tagi keywordami. Linki do artykułów, które są już w projekcie, stają się klikalne. W artykule przybywa tylko blok scrivener we front-matter." + Requirements)]
    public ImportSummary Import(
        [Description("Ścieżka artykułu względem katalogu wiki, np. Postacie/Ala.md")] string wikiPath,
        [Description("Podfolder w folderze wiki w binderze: UUID, tytuł albo ścieżka. Nieznany tytuł tworzy podfolder")] string? parent = null) =>
        Use((project, store) =>
        {
            var result = ImportSummary.From(exchange.Import(project, store, wikiPath, parent));
            // Nowy artykuł może być celem linków w dokumentach zaimportowanych wcześniej.
            return result with { Reminder = reminder.Pending(project) };
        });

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

    [McpServerTool(Name = "link_status", ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false)]
    [Description("Stan powiązań z wiki: zsynchronizowane, do pull (zmieniła się wiki), do świadomego push (zmienił się Scrivener), konflikt, zerwane.")]
    public string Status(
        [Description(DocumentDescription + "; puste = wszystkie")] string? document = null,
        [Description("Ścieżka artykułu, zamiast dokumentu")] string? wikiPath = null,
        [Description("Numer strony wyniku, od 1")] int page = 1) => Use((project, store) =>
    {
        var pairs = sync.Status(project, store, document, wikiPath);
        var text = new StringBuilder($"Powiązań: {pairs.Count}\n");
        foreach (var group in pairs.GroupBy(p => p.State).OrderByDescending(g => g.Key))
        {
            text.Append("\n## ").Append(group.Key switch
            {
                LinkState.Synced => "Zsynchronizowane",
                LinkState.Pull => "Do pull (zmieniła się wiki)",
                LinkState.Push => "Do świadomego push (zmienił się Scrivener)",
                LinkState.Conflict => "Konflikt (zmieniły się obie strony)",
                _ => "Zerwane powiązanie",
            }).Append('\n').AppendJoin("", group.Select(p => $"- {p.Document} ↔ {p.WikiPath}{(p.Detail.Length > 0 ? $" — {p.Detail}" : "")}\n"));
        }

        return Paging.Page(text.ToString().TrimEnd(), page, options.Value.MaxResultChars);
    });

    [McpServerTool(Name = "pull_from_wiki", ReadOnly = false, Destructive = true, Idempotent = true, OpenWorld = false)]
    [Description("Aktualizuje powiązany dokument z artykułu wiki: treść, synopsę i keywordy. Podaj document albo all=true. " +
        "Gdy zmieniły się obie strony, niczego nie nadpisuje, tylko zapisuje wersję ze Scrivenera obok artykułu i pokazuje różnicę." + Requirements)]
    public string Pull(
        [Description(DocumentDescription)] string? document = null,
        [Description("true = wszystkie dokumenty, których artykuł się zmienił albo których wygląd można odświeżyć")] bool all = false,
        [Description("true odrzuca zmiany zrobione w Scrivenerze; tylko za zgodą autora i tylko dla jednego dokumentu. Przy zgodnych stronach wczytuje artykuł jeszcze raz, np. po podmianie pliku obrazu")] bool force = false) => Use((project, store) =>
    {
        if (all == !string.IsNullOrWhiteSpace(document) || (all && force))
        {
            throw new ScrivenerException("Podaj document albo all=true. Parametr force działa tylko z document.");
        }

        if (!all)
        {
            return Describe(sync.Pull(project, store, document!, force));
        }

        var text = new StringBuilder();
        foreach (var pair in sync.Status(project, store, null, null).Where(p => p.State is LinkState.Pull or LinkState.Conflict || p.IsOutdated))
        {
            string outcome;
            try
            {
                outcome = sync.Pull(project, store, pair.DocumentId!, false).Outcome;
            }
            catch (ScrivenerException e)
            {
                // Odmowa dla jednego dokumentu nie zatrzymuje pozostałych; wcześniejsze są już zapisane.
                outcome = e.Message;
            }

            text.Append("- ").Append(pair.Document).Append(" ↔ ").Append(pair.WikiPath).Append(": ").Append(outcome).Append('\n');
        }

        return text.Length > 0 ? Shortened(text.ToString().TrimEnd()) : "Nie ma nic do pobrania z wiki.";
    });

    [McpServerTool(Name = "push_to_wiki", ReadOnly = false, Destructive = true, Idempotent = true, OpenWorld = false)]
    [Description("Przenosi zmiany z dokumentu do istniejącego artykułu wiki. Wiki jest źródłem prawdy, więc najpierw wywołaj bez confirm, " +
        "pokaż autorowi podgląd i dopiero po jego zgodzie powtórz z confirm=true. Niezmienione akapity zachowują zapis z wiki." + Requirements)]
    public string Push(
        [Description(DocumentDescription)] string document,
        [Description("false = tylko podgląd; true = zapis, za zgodą autora")] bool confirm = false,
        [Description("true odrzuca zmiany zrobione w wiki; tylko za zgodą autora")] bool force = false,
        [Description("Numer strony podglądu, od 1")] int page = 1) =>
        Use((project, store) =>
        {
            var result = sync.Push(project, store, document, confirm, force);
            return confirm ? Describe(result) : Paging.Page(Text(result), page, options.Value.MaxResultChars);
        });

    private string Describe(SyncResult result) => Shortened(Text(result));

    /// <summary>Wynik zapisu nie ma stron: prośba o następną powtórzyłaby zapis.</summary>
    private string Shortened(string text) => text.Length <= options.Value.MaxResultChars
        ? text
        : text[..options.Value.MaxResultChars] + "\n… (skrócono; całość jest w dzienniku zmian)";

    private static string Text(SyncResult result) =>
        $"{result.Document} ↔ {result.WikiPath}\n{result.Outcome}" + (result.Difference.Length > 0 ? $"\n\nZmiany w artykule:\n{result.Difference}" : "");

    private T Use<T>(Func<Core.Project.ScrivenerProject, IWikiStore, T> operation) =>
        wiki.Use(store => session.Use(project => operation(project, store)));
}

public sealed record ImportSummary(string Id, string Document, IReadOnlyList<string> CreatedFolders, IReadOnlyList<string> CreatedKeywords, string? Reminder = null)
{
    public static ImportSummary From(PageResult r) => new(r.Id, r.Document, r.CreatedFolders, r.CreatedKeywords);
}
