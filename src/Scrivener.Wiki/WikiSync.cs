using System.Globalization;
using System.Text.RegularExpressions;
using Scrivener.Core;
using Scrivener.Core.IO;
using Scrivener.Core.Model;
using Scrivener.Core.Project;
using Scrivener.Core.Text;
using Scrivener.Core.Writing;

namespace Scrivener.Wiki;

public enum LinkState
{
    Synced,

    /// <summary>Zmienił się tylko artykuł.</summary>
    Pull,

    /// <summary>Zmienił się tylko dokument.</summary>
    Push,

    Conflict,

    /// <summary>Brakuje jednej ze stron albo historii wymiany.</summary>
    Broken,
}

/// <summary>Stan jednej pary. <c>DocumentId</c> jest <c>null</c>, gdy artykuł wskazuje dokument, którego nie ma.</summary>
public sealed record LinkStatus(LinkState State, string? DocumentId, string Document, string WikiPath, string Detail)
{
    /// <summary>Treść jest zgodna, ale pull pokaże ją lepiej, np. z klikalnym linkiem do niedawno zaimportowanego artykułu.</summary>
    public bool IsOutdated { get; init; }
}

/// <summary>Wynik wymiany. <c>Difference</c> pokazuje zmiany artykułu.</summary>
public sealed record SyncResult(string Outcome, string Document, string WikiPath, string Difference);

/// <summary>
/// Aktualizacja powiązanych par. Wiki jest źródłem prawdy, więc pull jest rutyną, a push wymaga potwierdzenia.
/// Gdy zmieniły się obie strony, nic nie zostaje nadpisane bez <c>force</c>.
/// </summary>
public sealed partial class WikiSync(ProjectEditor editor, TimeProvider clock)
{
    private sealed record Pair(LinkStatus Status, BinderItem Item, WikiArticle Article, WikiState Last, ArticleView View);

    /// <summary>Stan wszystkich par albo jednej, wskazanej dokumentem lub ścieżką artykułu.</summary>
    public IReadOnlyList<LinkStatus> Status(ScrivenerProject project, IWikiStore store, string? document, string? wikiPath)
    {
        if (!string.IsNullOrWhiteSpace(document))
        {
            return [Check(project, store, new LinkedArticles(project, store), Linked(project, document)).Status];
        }

        var items = project.Items(includeTrash: true).Where(i => project.Definitions.WikiPath(i) is not null).ToList();
        var result = LinkedDocuments(project, store);
        foreach (var path in store.List())
        {
            WikiArticle article;
            try
            {
                article = store.Read(path);
            }
            catch (ScrivenerException)
            {
                // Nieczytelny artykuł zgłasza wiki_list; tu liczą się tylko powiązania.
                continue;
            }

            if (article.Link is { } link && Same(link.Project, project.Identifier)
                && !items.Exists(i => Same(i.Id, link.DocumentId) && Same(project.Definitions.WikiPath(i)!, path)))
            {
                result.Add(new LinkStatus(LinkState.Broken, null, "?", path, $"artykuł wskazuje dokument {link.DocumentId}, który nie jest z nim powiązany"));
            }
        }

        if (string.IsNullOrWhiteSpace(wikiPath))
        {
            return result;
        }

        var wanted = WikiPaths.Normalize(wikiPath);
        var matching = result.FindAll(s => Same(s.WikiPath, wanted));
        return matching.Count > 0 ? matching : throw new ScrivenerException($"Artykuł {wanted} nie jest powiązany z tym projektem.");
    }

    /// <summary>Stan dokumentów z polem <c>WikiPath</c>, bez szukania osieroconych artykułów w całej wiki.</summary>
    public List<LinkStatus> LinkedDocuments(ScrivenerProject project, IWikiStore store)
    {
        var linked = new LinkedArticles(project, store);
        return [.. project.Items(includeTrash: true).Where(i => project.Definitions.WikiPath(i) is not null).Select(i => Check(project, store, linked, i).Status)];
    }

    /// <summary>Aktualizuje dokument z artykułu. <paramref name="force"/> odrzuca zmiany zrobione w Scrivenerze.</summary>
    public SyncResult Pull(ScrivenerProject project, IWikiStore store, string document, bool force)
    {
        var item = Linked(project, document);
        var (status, _, article, last, view) = Verified(project, store, item);
        if (status is { State: LinkState.Synced, IsOutdated: false } && !force)
        {
            return new SyncResult("bez zmian: obie strony są zgodne", item.Path, article.Path, "");
        }

        if (!force && status.State == LinkState.Conflict)
        {
            return SaveConflict(project, store, item, article, last, view, "pull_from_wiki");
        }

        if (!force && status.State == LinkState.Push)
        {
            throw new ScrivenerException(
                $"Zmienił się tylko dokument „{item.Title}”, a pull odrzuciłby te zmiany. Użyj push_to_wiki albo, za zgodą autora, force=true.");
        }

        // Obraz, którego pliku brakowało, dokument pokazuje dosłownie, więc też zajmuje miejsce z artykułu.
        var content = project.ReadContent(item);
        if (content.ImageCount > 0 && content.ImageCount + view.CountImages(content.PlainText) > view.CountImages(last.Article))
        {
            throw new ScrivenerException($"Dokument „{item.Title}” ma obraz wstawiony w Scrivenerze, a zastąpienie treści by go usunęło.");
        }

        var linked = article.WithLink(project.Identifier, item.Id, clock.GetUtcNow());
        editor.PullArticle(project, item, new ArticleContent(
            article.Path, article.Body, view.Show(Lines(article.Body)), article.Summary, article.Tags, article.Unlinked, linked.ToBytes(), view.Image));
        if (status.State == LinkState.Synced)
        {
            return new SyncResult("odświeżono wygląd dokumentu; treść się nie zmieniła", item.Path, article.Path, "");
        }

        var title = article.Title == item.Title ? "" : $" Tytuł artykułu to „{article.Title}”; serwer nie zmienia tytułów w binderze.";
        return new SyncResult("zaktualizowano dokument." + title, item.Path, article.Path, TextDiff.Render(last.Article, article.Unlinked));
    }

    /// <summary>
    /// Przenosi zmiany z dokumentu do artykułu. Bez <paramref name="confirm"/> tylko pokazuje, co by się zmieniło.
    /// <paramref name="force"/> odrzuca zmiany zrobione w wiki.
    /// </summary>
    public SyncResult Push(ScrivenerProject project, IWikiStore store, string document, bool confirm, bool force)
    {
        var item = Linked(project, document);
        var (status, _, article, last, view) = Verified(project, store, item);
        if (status.State == LinkState.Synced)
        {
            return new SyncResult("bez zmian: obie strony są zgodne", item.Path, article.Path, "");
        }

        if (!force && status.State == LinkState.Pull)
        {
            throw new ScrivenerException(
                $"Zmienił się tylko artykuł {article.Path}, a push odrzuciłby te zmiany. Użyj pull_from_wiki albo, za zgodą autora, force=true.");
        }

        if (!force && confirm && status.State == LinkState.Conflict)
        {
            return SaveConflict(project, store, item, article, last, view, "push_to_wiki");
        }

        var updated = FromDocument(project, item, article, last, view, force || status.State == LinkState.Conflict);
        var difference = TextDiff.Render(article.Unlinked, updated.Unlinked);
        if (!confirm)
        {
            return new SyncResult(
                (status.State == LinkState.Conflict ? "KONFLIKT: zmieniły się obie strony. " : "") +
                "Podgląd, nic nie zapisano. Pokaż go autorowi i po jego zgodzie wywołaj ponownie z confirm=true" +
                (status.State is LinkState.Push ? "." : " i force=true, żeby odrzucić zmiany z wiki."),
                item.Path, article.Path, difference);
        }

        var linked = updated.WithLink(project.Identifier, item.Id, clock.GetUtcNow());
        editor.PushArticle(project, item, article.Path, article.Unlinked, updated.Unlinked, linked.ToBytes());
        return new SyncResult("zapisano w wiki", item.Path, article.Path, difference);
    }

    private static BinderItem Linked(ScrivenerProject project, string document)
    {
        var item = project.Find(document);
        return project.Definitions.WikiPath(item) is not null
            ? item
            : throw new ScrivenerException($"„{item.Title}” nie jest powiązany z artykułem wiki.");
    }

    private Pair Verified(ScrivenerProject project, IWikiStore store, BinderItem item)
    {
        var (status, pair) = Check(project, store, new LinkedArticles(project, store), item);
        return pair ?? throw new ScrivenerException($"Zerwane powiązanie „{item.Path}” ↔ {status.WikiPath}: {status.Detail}.");
    }

    private (LinkStatus Status, Pair? Pair) Check(ScrivenerProject project, IWikiStore store, LinkedArticles linked, BinderItem item)
    {
        var path = project.Definitions.WikiPath(item)!;
        if (item.IsInTrash || item.IsInDraft)
        {
            return Broken(item.IsInTrash ? "dokument leży w koszu" : "dokument leży w manuskrypcie, a proza nie jest wymieniana z wiki");
        }

        WikiArticle article;
        try
        {
            if (!store.Exists(path))
            {
                return Broken("nie ma takiego artykułu; mógł zostać przeniesiony lub usunięty");
            }

            article = store.Read(path);
        }
        catch (ScrivenerException e)
        {
            return Broken(e.Message.TrimEnd('.'));
        }

        if (article.FrontMatterError is not null)
        {
            return Broken("front-matter artykułu jest nieczytelny");
        }

        if (article.Link is not { } link || !Same(link.DocumentId, item.Id) || !Same(link.Project, project.Identifier))
        {
            return Broken("artykuł nie wskazuje tego dokumentu");
        }

        var view = linked.View(path, article.Body);
        var shown = view.Show(Lines(article.Body));
        var last = editor.LastExchange(project, item);
        if (last is null || !Same(last.Path, path))
        {
            // Bez dziennika wiadomo tylko tyle, czy artykuł się zmienił. Jeśli nie, jest stanem odniesienia.
            if (link.SyncHash != article.SyncHash)
            {
                return Broken("dziennik nie zna ostatniej wymiany, a artykuł się od niej zmienił. Usuń powiązanie i zaimportuj artykuł ponownie");
            }

            last = ProjectEditor.StateFrom(project, article.Title, new ArticleContent(
                path, article.Body, shown, article.Summary, article.Tags, article.Unlinked, []));
        }

        var now = ProjectEditor.CurrentState(project, item, path, article.Unlinked);
        List<string> changes = [];
        Add(now.Body != last.Body && Comparable(now.Body) != Comparable(last.Body), "treść");
        Add(now.Synopsis != last.Synopsis, "synopsa");
        Add(!SameNames(now.Keywords, last.Keywords), "keywordy");
        Add(last.Title is not null && now.Title != last.Title, "tytuł");
        var state = (article.Unlinked != last.Article, changes.Count > 0) switch
        {
            (false, false) => LinkState.Synced,
            (true, false) => LinkState.Pull,
            (false, true) => LinkState.Push,
            _ => LinkState.Conflict,
        };
        var outdated = state == LinkState.Synced && editor.IsOutdated(project, item, shown);
        var status = new LinkStatus(
            state, item.Id, item.Path, article.Path,
            outdated ? "pull_from_wiki poprawi wygląd, np. linki" : changes.Count > 0 ? "w Scrivenerze zmieniono: " + string.Join(", ", changes) : "")
        { IsOutdated = outdated };
        return (status, new Pair(status, item, article, last, view));

        // Ten sam link może być w jednym stanie zapisany dosłownie, a w drugim jako wewnętrzny.
        string Comparable(string text) => BlankLines().Replace(MarkdownMerge.Render(view.Show(text), project.Styles).ToMarkdown(), "\n");

        (LinkStatus, Pair?) Broken(string detail) => (new LinkStatus(LinkState.Broken, item.Id, item.Path, path, detail), null);

        void Add(bool changed, string name)
        {
            if (changed)
            {
                changes.Add(name);
            }
        }
    }

    /// <summary>Artykuł z treścią i polami z dokumentu. Niezmienione akapity i pola zachowują zapis z wiki.</summary>
    private static WikiArticle FromDocument(ScrivenerProject project, BinderItem item, WikiArticle article, WikiState last, ArticleView view, bool force)
    {
        var body = MarkdownMerge.Apply(article.Body, project.ReadContent(item), project.ReadComments(item), project.Styles, view);
        body = view.RestoreMovedImages(body);
        // Tytuł mógł się różnić już po pull, bo serwer nie zmienia tytułów w binderze. To nie jest zmiana autora.
        var renamed = item.Title != article.Title && (force || (last.Title is not null && last.Title != item.Title));
        var synopsis = project.ReadSynopsis(item);
        var keywords = project.Definitions.KeywordsOf(item);
        return article.With(
            body,
            renamed ? item.Title : null,
            synopsis == article.Summary.ReplaceLineEndings("\n").Trim() ? null : synopsis,
            SameNames(keywords, article.Tags) ? null : keywords);
    }

    private SyncResult SaveConflict(ScrivenerProject project, IWikiStore store, BinderItem item, WikiArticle article, WikiState last, ArticleView view, string tool)
    {
        var mine = FromDocument(project, item, article, last, view, force: true).WithoutLink().Text;
        var name = article.Path[..^WikiPaths.Extension.Length] + WritePolicy.ConflictMark;
        var existing = store.List().FirstOrDefault(p => p.StartsWith(name, StringComparison.OrdinalIgnoreCase) && store.Read(p).Text == mine);
        var path = existing ?? $"{name}{clock.GetLocalNow().ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture)}{WikiPaths.Extension}";
        if (existing is null)
        {
            editor.SaveConflict(project, item, tool, path, mine);
        }

        return new SyncResult(
            $"KONFLIKT: zmieniły się obie strony, więc niczego nie nadpisano. Wersja ze Scrivenera jest w {path}. " +
            "Pokaż autorowi różnicę (wiki → Scrivener). Po jego decyzji: pull_from_wiki z force=true zostawia wersję z wiki, " +
            "a push_to_wiki z confirm=true i force=true wersję ze Scrivenera.",
            item.Path, article.Path, TextDiff.Render(article.Unlinked, mine.ReplaceLineEndings("\n")));
    }

    private static string Lines(string text) => text.ReplaceLineEndings("\n");

    private static bool SameNames(IEnumerable<string> a, IEnumerable<string> b) => a.ToHashSet(StringComparer.OrdinalIgnoreCase).SetEquals(b);

    private static bool Same(string a, string b) => string.Equals(a, b, StringComparison.OrdinalIgnoreCase);

    [GeneratedRegex(@"\n{2,}")]
    private static partial Regex BlankLines();
}
