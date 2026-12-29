using System.Text;

using Scrivener.Core.Common.Exceptions;
using Scrivener.Core.Common.Models;
using Scrivener.Core.IO.Abstractions;
using Scrivener.Core.Project.Models;
using Scrivener.Core.Project.Services;
using Scrivener.Core.Text.Abstractions;
using Scrivener.Core.Writing.Models;
using Scrivener.Core.Writing.Services;
using Scrivener.Wiki.Exchange.Models;
using Scrivener.Wiki.Storage.Abstractions;


namespace Scrivener.Wiki.Exchange.Services;

/// <summary>Exchange of articles between the wiki and the project. Each operation changes both sides in a single write that can be undone.</summary>
public sealed partial class WikiExchange
{
    private readonly ArticleEditor _editor;
    private readonly TimeProvider _clock;
    private readonly IMarkdownMerge _merge;
    private readonly IYamlText _yaml;
    private readonly IWikiArticleReader _articles;
    private readonly IWikiPaths _paths;

    public WikiExchange(ArticleEditor editor, TimeProvider clock, IMarkdownMerge merge, IYamlText yaml, IWikiArticleReader articles, IWikiPaths paths)
    {
        ArgumentNullException.ThrowIfNull(editor);
        ArgumentNullException.ThrowIfNull(clock);
        ArgumentNullException.ThrowIfNull(merge);
        ArgumentNullException.ThrowIfNull(yaml);
        ArgumentNullException.ThrowIfNull(articles);
        ArgumentNullException.ThrowIfNull(paths);

        _editor = editor;
        _clock = clock;
        _merge = merge;
        _yaml = yaml;
        _articles = articles;
        _paths = paths;
    }

    /// <summary>Creates a document from an article and links the two.</summary>
    public PageResult Import(ScrivenerProject project, IWikiStore store, string path, string? parent)
    {
        var article = store.Read(path);
        if (Linked(project, article.Path) is { } existing)
        {
            throw new ScrivenerException($"The article {article.Path} is already linked to the document “{existing.Path}” ({existing.Id}).");
        }

        // A document removed from the project or lying in the trash does not block another import.
        if (article.Link is { } link && !Same(link.Project, project.Identifier))
        {
            throw new ScrivenerException($"The article {article.Path} is linked to another project. Remove that link first.");
        }

        var id = Guid.NewGuid().ToString("D").ToUpperInvariant();
        var linked = article.WithLink(project.Identifier, id, _clock.GetUtcNow());
        var view = new LinkedArticles(project, store, _merge).View(article.Path, article.Body);
        return _editor.ImportArticle(project, new ArticleImport(
            id, article.Path, article.Title, article.Body, view.Show(article.Body.ReplaceLineEndings("\n")), article.Summary, article.Tags, parent, article.Unlinked,
            new ArticleFile(article.ToBytes(), linked.ToBytes()), view.Image));
    }

    /// <summary>Creates a new article from a document outside the manuscript and links the two.</summary>
    public ExportResult Export(ScrivenerProject project, IWikiStore store, string document, string? path)
    {
        var item = project.Find(document);
        if (item.IsInDraft)
        {
            throw new ScrivenerException($"“{item.Title}” is in the manuscript, and prose does not go to the wiki.");
        }

        if (item.IsInTrash || item.Parent is null && item.Type is BinderItemTypes.Research or BinderItemTypes.Trash)
        {
            throw new ScrivenerException($"“{item.Title}” is a main folder or an item in the trash, so no article can be made from it.");
        }

        if (project.Definitions.WikiPath(item) is { } current)
        {
            throw new ScrivenerException($"“{item.Title}” is already linked to the article {current}.");
        }

        var target = _paths.ForNewFile(string.IsNullOrWhiteSpace(path) ? _paths.FileName(item.Title) : path);
        if (store.Exists(target))
        {
            throw new ScrivenerException($"The article {target} already exists. Give another path or import it with {ToolNames.ImportFromWiki}.");
        }

        var article = _articles.Parse(target, Encoding.UTF8.GetBytes(NewArticle(project, item, new LinkedArticles(project, store, _merge).View(target, ""))));
        var linked = article.WithLink(project.Identifier, item.Id, _clock.GetUtcNow());
        _editor.ExportArticle(project, item, target, new ArticleFile(null, linked.ToBytes()), article.Unlinked);
        return new ExportResult(item.Path, target);
    }

    /// <summary>Removes the link on both sides. Also works when the article is gone.</summary>
    public ExportResult Unlink(ScrivenerProject project, IWikiStore store, string document)
    {
        var item = project.Find(document);
        var path = project.Definitions.WikiPath(item) ?? throw new ScrivenerException($"“{item.Title}” is not linked to a wiki article.");
        // The link in the article may already point to another document; it is then left alone.
        var article = store.Exists(path) ? store.Read(path) : null;
        var isMine = article?.Link is { } link && Same(link.DocumentId, item.Id) && Same(link.Project, project.Identifier);
        _editor.Unlink(project, item, path, isMine ? new ArticleFile(article!.ToBytes(), article.WithoutLink().ToBytes()) : null);
        return new ExportResult(item.Path, path);
    }

    private static BinderItem? Linked(ScrivenerProject project, string path) =>
        project.Items().FirstOrDefault(i => project.Definitions.WikiPath(i) is { } p && string.Equals(p, path, StringComparison.OrdinalIgnoreCase));

    private string NewArticle(ScrivenerProject project, BinderItem item, ArticleView view)
    {
        var text = new StringBuilder("---\n").Append("title: ").Append(_yaml.Scalar(item.Title)).Append('\n');
        if (project.ReadSynopsis(item) is { Length: > 0 } synopsis)
        {
            text.Append("summary: ").Append(_yaml.Scalar(synopsis)).Append('\n');
        }

        if (project.Definitions.KeywordsOf(item) is { Count: > 0 } keywords)
        {
            text.Append("tags:\n").AppendJoin("", keywords.Select(k => $"  - {_yaml.Scalar(k)}\n"));
        }

        text.Append("---\n");
        var body = _merge.Apply("", project.ReadContent(item), project.ReadComments(item), project.Styles, view);
        return body.Length > 0 ? text.Append('\n').Append(body).ToString() : text.ToString();
    }

    private static bool Same(string a, string b) => string.Equals(a, b, StringComparison.OrdinalIgnoreCase);
}