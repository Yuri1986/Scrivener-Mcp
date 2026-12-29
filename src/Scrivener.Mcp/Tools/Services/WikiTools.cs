using System.ComponentModel;
using System.Globalization;
using System.Text;

using Microsoft.Extensions.Options;

using ModelContextProtocol.Server;

using Scrivener.Core.Common.Exceptions;
using Scrivener.Core.Common.Models;
using Scrivener.Core.Configuration.Models;
using Scrivener.Mcp.Hosting.Abstractions;
using Scrivener.Mcp.Hosting.Services;
using Scrivener.Wiki.Storage.Abstractions;
using Scrivener.Wiki.Storage.Models;


namespace Scrivener.Mcp.Tools.Services;

/// <summary>Reading the local wiki.</summary>
[McpServerToolType]
public sealed class WikiTools
{
    private const string FolderDescription = "Folder in the wiki, e.g. Characters; empty = the whole wiki";

    private readonly WikiSession _wiki;
    private readonly ProjectSession _session;
    private readonly IOptions<ServerOptions> _options;
    private readonly IPager _pager;

    public WikiTools(WikiSession wiki, ProjectSession session, IOptions<ServerOptions> options, IPager pager)
    {
        ArgumentNullException.ThrowIfNull(wiki);
        ArgumentNullException.ThrowIfNull(session);
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(pager);

        _wiki = wiki;
        _session = session;
        _options = options;
        _pager = pager;
    }

    [McpServerTool(Name = ToolNames.WikiList, ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false)]
    [Description("Articles in the wiki: path, title, tags, summary and link to a Scrivener document.")]
    public string List(
        [Description(FolderDescription)] string? folder = null,
        [Description("Only articles with this tag; “a” also covers “a/b”")] string? tag = null,
        [Description("Page number of the result, from 1")] int page = 1) => _wiki.Use(store =>
    {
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
                DescribeLink(article.Link),
                article.FrontMatterError is { } problem ? $"unreadable front matter: {problem}" : null,
            ];
            text.Append("- ").Append(path).Append(" — ").AppendJoin("; ", facts.Where(f => f is not null)).Append('\n');
        }

        return Page(text.Insert(0, $"Articles: {count}\n\n"), page);
    });

    [McpServerTool(Name = ToolNames.WikiRead, ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false)]
    [Description("A wiki article verbatim, including front matter, preceded by a list of its links to other articles.")]
    public string Read(
        [Description("Path relative to the wiki directory, e.g. Characters/Ala.md")] string path,
        [Description("Page number of the result, from 1")] int page = 1) => _wiki.Use(store =>
    {
        var article = store.Read(path);
        var text = new StringBuilder($"Article: {article.Path}\n");
        var links = store.Dialect.FindLinks(article.Body);
        if (links.Count > 0)
        {
            var articles = store.List();
            text.Append("Links: ")
                .AppendJoin("; ", links.Select(l => store.Dialect.Resolve(l, article.Path, articles) ?? $"{l.Target} (no such article)").Distinct()).Append('\n');
        }

        if (DescribeLink(article.Link) is { } link)
        {
            text.Append("Scrivener: ").Append(link).Append('\n');
        }

        return Page(text.Append('\n').Append(article.Text), page);
    });

    [McpServerTool(Name = ToolNames.WikiSearch, ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false)]
    [Description("Searches for literal text in wiki articles, including front matter and paths. Returns the matching lines.")]
    public string Search(
        [Description("Text to search for")] string query,
        [Description(FolderDescription)] string? folder = null,
        [Description("Match case")] bool caseSensitive = false,
        [Description("Page number of the result, from 1")] int page = 1) => _wiki.Use(store =>
    {
        var needle = query.Trim().Normalize(NormalizationForm.FormC);
        if (needle.Length == 0)
        {
            throw new ScrivenerException("The parameter query must not be empty.");
        }

        var comparison = caseSensitive ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase;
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

        return Page(text.Insert(0, $"Matches for “{query}”: {hits}\n"), page);

        bool Matches(string value) => value.Normalize(NormalizationForm.FormC).Contains(needle, comparison);
    });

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

    private string? DescribeLink(ScrivenerLink? link)
    {
        return link is null
            ? null
            : _session.Current is not { } project
            ? $"linked to document {link.DocumentId}"
            : !string.Equals(project.Identifier, link.Project, StringComparison.OrdinalIgnoreCase)
            ? "linked to another project"
            : project.ItemsWithTrash().FirstOrDefault(i => string.Equals(i.Id, link.DocumentId, StringComparison.OrdinalIgnoreCase)) is { } item
            ? $"linked to “{item.Path}”"
            : $"linked to document {link.DocumentId}, which is not in the project";
    }

    private string Page(StringBuilder text, int page) => _pager.Page(text.ToString().TrimEnd(), page, _options.Value.MaxResultChars);
}