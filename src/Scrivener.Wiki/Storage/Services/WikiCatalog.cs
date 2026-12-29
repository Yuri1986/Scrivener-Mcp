using System.Globalization;
using System.Text;

using Scrivener.Core.Common.Exceptions;
using Scrivener.Core.Project.Services;
using Scrivener.Wiki.Storage.Abstractions;
using Scrivener.Wiki.Storage.Models;

namespace Scrivener.Wiki.Storage.Services;

/// <summary>What a reader sees of the wiki: the list of articles, one article, and the lines with a text.</summary>
public sealed class WikiCatalog
{
    /// <summary>The articles of a folder with their title, tags, summary and link. An unreadable file is listed with its error.</summary>
    /// <param name="store">Wiki.</param>
    /// <param name="folder">Folder in the wiki; nothing = the whole wiki.</param>
    /// <param name="tag">Only articles with this tag; <c>a</c> also covers <c>a/b</c>.</param>
    /// <param name="project">The open project, to say where a link leads; <c>null</c> when none is open.</param>
    public string List(IWikiStore store, string? folder, string? tag, ScrivenerProject? project)
    {
        ArgumentNullException.ThrowIfNull(store);

        var text = new StringBuilder();
        var wanted = tag?.Trim().TrimStart('#') ?? "";
        var count = 0;
        foreach (var (path, article, error) in Articles(store, folder))
        {
            if (article is null)
            {
                text.Append(CultureInfo.InvariantCulture, $"- {path} — {error}\n");
                continue;
            }

            var tags = article.Tags.Union(store.Dialect.FindTags(article.Body), StringComparer.OrdinalIgnoreCase).ToList();
            if (wanted.Length > 0 && !tags.Exists(t => string.Equals(t, wanted, StringComparison.OrdinalIgnoreCase)
                || t.StartsWith(wanted + "/", StringComparison.OrdinalIgnoreCase)))
            {
                continue;
            }

            count++;
            string?[] facts =
            [
                article.Title,
                tags.Count > 0 ? "tags: " + string.Join(", ", tags) : null,
                article.Summary.Length > 0 ? article.Summary.ReplaceLineEndings(" ") : null,
                DescribeLink(article.Link, project),
                article.FrontMatterError is { } problem ? $"unreadable front matter: {problem}" : null,
            ];
            text.Append("- ").Append(path).Append(" — ").AppendJoin("; ", facts.Where(f => f is not null)).Append('\n');
        }

        return text.Insert(0, $"Articles: {count}\n\n").ToString();
    }

    /// <summary>An article verbatim, preceded by its links to other articles and to the project.</summary>
    public string Read(IWikiStore store, string path, ScrivenerProject? project)
    {
        ArgumentNullException.ThrowIfNull(store);

        var article = store.Read(path);
        var text = new StringBuilder($"Article: {article.Path}\n");
        var links = store.Dialect.FindLinks(article.Body);
        if (links.Count > 0)
        {
            var articles = store.List();
            text.Append("Links: ")
                .AppendJoin("; ", links.Select(l => store.Dialect.Resolve(l, article.Path, articles) ?? $"{l.Target} (no such article)").Distinct()).Append('\n');
        }

        if (DescribeLink(article.Link, project) is { } link)
        {
            text.Append("Scrivener: ").Append(link).Append('\n');
        }

        return text.Append('\n').Append(article.Text).ToString();
    }

    /// <summary>The lines with a literal text, including front matter and paths.</summary>
    public string Search(IWikiStore store, string query, string? folder, StringComparison comparison)
    {
        ArgumentNullException.ThrowIfNull(store);
        ArgumentNullException.ThrowIfNull(query);

        var needle = query.Trim().Normalize(NormalizationForm.FormC);
        if (needle.Length == 0)
        {
            throw new ScrivenerException("The parameter query must not be empty.");
        }

        var text = new StringBuilder();
        var hits = 0;
        foreach (var (path, article, error) in Articles(store, folder))
        {
            var lines = (article?.Text ?? "").ReplaceLineEndings("\n").Split('\n').Where(Matches).ToList();
            if (lines.Count > 0 || Matches(path))
            {
                hits += Math.Max(1, lines.Count);
                text.Append(CultureInfo.InvariantCulture, $"\n## {path}\n").AppendJoin("", lines.Select(l => $"> {l.Trim()}\n"));
            }
            else if (error is not null)
            {
                text.Append(CultureInfo.InvariantCulture, $"\n## {path}\n{error}\n");
            }
        }

        return text.Insert(0, $"Matches for “{query}”: {hits}\n").ToString();

        bool Matches(string value) => value.Normalize(NormalizationForm.FormC).Contains(needle, comparison);
    }

    /// <summary>One unreadable file must not hide the other articles.</summary>
    private static IEnumerable<(string Path, WikiArticle? Article, string? Error)> Articles(IWikiStore store, string? folder)
    {
        var prefix = folder?.Trim().Replace('\\', '/').Trim('/') is { Length: > 0 } name ? name + "/" : "";
        foreach (var path in store.List().Where(p => p.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)))
        {
            WikiArticle? article = null;
            string? error = null;
            try
            {
                article = store.Read(path);
            }
            catch (Exception e) when (e is ScrivenerException or IOException or UnauthorizedAccessException)
            {
                error = e.Message;
            }

            yield return (path, article, error);
        }
    }

    private static string? DescribeLink(ScrivenerLink? link, ScrivenerProject? project)
    {
        return link is null
            ? null
            : project is null
            ? $"linked to document {link.DocumentId}"
            : !link.IsOfProject(project.Identifier)
            ? "linked to another project"
            : project.ItemsWithTrash().FirstOrDefault(i => link.PointsTo(project.Identifier, i.Id)) is { } item
            ? $"linked to “{item.Path}”"
            : $"linked to document {link.DocumentId}, which is not in the project";
    }
}