using System.Text;
using Scrivener.Core;
using Scrivener.Core.IO;
using Scrivener.Core.Model;
using Scrivener.Core.Project;
using Scrivener.Core.Text;
using Scrivener.Core.Writing;

namespace Scrivener.Wiki;

public sealed record ExportResult(string Document, string WikiPath);

/// <summary>Wymiana artykułów między wiki a projektem. Każda operacja zmienia obie strony w jednym zapisie, który można cofnąć.</summary>
public sealed partial class WikiExchange(ProjectEditor editor, TimeProvider clock)
{
    /// <summary>Tworzy dokument z artykułu i wiąże go z nim.</summary>
    public PageResult Import(ScrivenerProject project, IWikiStore store, string path, string? parent)
    {
        var article = store.Read(path);
        if (Linked(project, article.Path) is { } existing)
        {
            throw new ScrivenerException($"Artykuł {article.Path} jest już powiązany z dokumentem „{existing.Path}” ({existing.Id}).");
        }

        // Dokument usunięty z projektu albo leżący w koszu nie blokuje ponownego importu.
        if (article.Link is { } link && !Same(link.Project, project.Identifier))
        {
            throw new ScrivenerException($"Artykuł {article.Path} jest powiązany z innym projektem. Najpierw usuń tamto powiązanie.");
        }

        var id = Guid.NewGuid().ToString("D").ToUpperInvariant();
        var linked = article.WithLink(project.Identifier, id, clock.GetUtcNow());
        var view = new LinkedArticles(project, store).View(article.Path, article.Body);
        return editor.ImportArticle(project, new ArticleImport(
            id, article.Path, article.Title, article.Body, view.Show(article.Body.ReplaceLineEndings("\n")), article.Summary, article.Tags, parent, article.Unlinked, linked.ToBytes(), view.Image));
    }

    /// <summary>Tworzy nowy artykuł z dokumentu spoza manuskryptu i wiąże go z nim.</summary>
    public ExportResult Export(ScrivenerProject project, IWikiStore store, string document, string? path)
    {
        var item = project.Find(document);
        if (item.IsInDraft)
        {
            throw new ScrivenerException($"„{item.Title}” leży w manuskrypcie, a proza nie trafia do wiki.");
        }

        if (item.IsInTrash || item.Parent is null && item.Type is BinderItemTypes.Research or BinderItemTypes.Trash)
        {
            throw new ScrivenerException($"„{item.Title}” to folder główny albo element kosza, więc nie można z niego utworzyć artykułu.");
        }

        if (project.Definitions.WikiPath(item) is { } current)
        {
            throw new ScrivenerException($"„{item.Title}” jest już powiązany z artykułem {current}.");
        }

        var target = WikiPaths.ForNewFile(string.IsNullOrWhiteSpace(path) ? WikiPaths.FileName(item.Title) : path);
        if (store.Exists(target))
        {
            throw new ScrivenerException($"Artykuł {target} już istnieje. Podaj inną ścieżkę albo zaimportuj go przez import_from_wiki.");
        }

        var article = WikiArticle.Parse(target, Encoding.UTF8.GetBytes(NewArticle(project, item, new LinkedArticles(project, store).View(target, ""))));
        var linked = article.WithLink(project.Identifier, item.Id, clock.GetUtcNow());
        editor.ExportArticle(project, item, target, linked.ToBytes(), article.Unlinked);
        return new ExportResult(item.Path, target);
    }

    /// <summary>Usuwa powiązanie po obu stronach. Działa też, gdy artykułu już nie ma.</summary>
    public ExportResult Unlink(ScrivenerProject project, IWikiStore store, string document)
    {
        var item = project.Find(document);
        var path = project.Definitions.WikiPath(item) ?? throw new ScrivenerException($"„{item.Title}” nie jest powiązany z artykułem wiki.");
        // Powiązanie w artykule może już wskazywać inny dokument; wtedy go nie ruszamy.
        var article = store.Exists(path) ? store.Read(path) : null;
        var isMine = article?.Link is { } link && Same(link.DocumentId, item.Id) && Same(link.Project, project.Identifier);
        editor.Unlink(project, item, path, isMine ? article!.WithoutLink().ToBytes() : null);
        return new ExportResult(item.Path, path);
    }

    private static BinderItem? Linked(ScrivenerProject project, string path) =>
        project.Items().FirstOrDefault(i => project.Definitions.WikiPath(i) is { } p && string.Equals(p, path, StringComparison.OrdinalIgnoreCase));

    private static string NewArticle(ScrivenerProject project, BinderItem item, ArticleView view)
    {
        var text = new StringBuilder("---\n").Append("title: ").Append(YamlText.Scalar(item.Title)).Append('\n');
        if (project.ReadSynopsis(item) is { Length: > 0 } synopsis)
        {
            text.Append("summary: ").Append(YamlText.Scalar(synopsis)).Append('\n');
        }

        if (project.Definitions.KeywordsOf(item) is { Count: > 0 } keywords)
        {
            text.Append("tags:\n").AppendJoin("", keywords.Select(k => $"  - {YamlText.Scalar(k)}\n"));
        }

        text.Append("---\n");
        var body = MarkdownMerge.Apply("", project.ReadContent(item), project.ReadComments(item), project.Styles, view);
        return body.Length > 0 ? text.Append('\n').Append(body).ToString() : text.ToString();
    }

    private static bool Same(string a, string b) => string.Equals(a, b, StringComparison.OrdinalIgnoreCase);
}
