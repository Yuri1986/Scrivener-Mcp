using System.ComponentModel;
using System.Globalization;
using System.Text;
using Microsoft.Extensions.Options;
using ModelContextProtocol.Server;
using Scrivener.Core;
using Scrivener.Core.Configuration;
using Scrivener.Mcp.Hosting;
using Scrivener.Wiki;

namespace Scrivener.Mcp.Tools;

/// <summary>Czytanie lokalnej wiki.</summary>
[McpServerToolType]
public sealed class WikiTools(WikiSession wiki, ProjectSession session, IOptions<ServerOptions> options)
{
    private const string FolderDescription = "Folder w wiki, np. Postacie; puste = cała wiki";

    [McpServerTool(Name = "wiki_list", ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false)]
    [Description("Artykuły w wiki: ścieżka, tytuł, tagi, streszczenie i powiązanie z dokumentem Scrivenera.")]
    public string List(
        [Description(FolderDescription)] string? folder = null,
        [Description("Tylko artykuły z tym tagiem; „a” obejmuje też „a/b”")] string? tag = null,
        [Description("Numer strony wyniku, od 1")] int page = 1) => wiki.Use((store, dialect) =>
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

            var tags = article.Tags.Union(dialect.FindTags(article.Body), StringComparer.OrdinalIgnoreCase).ToList();
            if (wanted.Length > 0 && !tags.Exists(t => string.Equals(t, wanted, StringComparison.OrdinalIgnoreCase)
                || t.StartsWith(wanted + "/", StringComparison.OrdinalIgnoreCase)))
            {
                continue;
            }

            count++;
            string?[] facts =
            [
                article.Title,
                tags.Count > 0 ? "tagi: " + string.Join(", ", tags) : null,
                article.Summary.Length > 0 ? article.Summary.ReplaceLineEndings(" ") : null,
                DescribeLink(article.Link),
                article.FrontMatterError is { } problem ? $"nieczytelny front-matter: {problem}" : null,
            ];
            text.Append("- ").Append(path).Append(" — ").AppendJoin("; ", facts.Where(f => f is not null)).Append('\n');
        }

        return Page(text.Insert(0, $"Artykułów: {count}\n\n"), page);
    });

    [McpServerTool(Name = "wiki_read", ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false)]
    [Description("Artykuł wiki dosłownie, razem z front-matter, poprzedzony listą linków do innych artykułów.")]
    public string Read(
        [Description("Ścieżka względem katalogu wiki, np. Postacie/Ala.md")] string path,
        [Description("Numer strony wyniku, od 1")] int page = 1) => wiki.Use((store, dialect) =>
    {
        var article = store.Read(path);
        var text = new StringBuilder($"Artykuł: {article.Path}\n");
        var links = dialect.FindLinks(article.Body);
        if (links.Count > 0)
        {
            var articles = store.List();
            text.Append("Linki: ")
                .AppendJoin("; ", links.Select(l => dialect.Resolve(l, article.Path, articles) ?? $"{l.Target} (nie ma takiego artykułu)").Distinct()).Append('\n');
        }

        if (DescribeLink(article.Link) is { } link)
        {
            text.Append("Scrivener: ").Append(link).Append('\n');
        }

        return Page(text.Append('\n').Append(article.Text), page);
    });

    [McpServerTool(Name = "wiki_search", ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false)]
    [Description("Szuka dosłownego tekstu w artykułach wiki, także we front-matter i w ścieżkach. Zwraca wiersze z trafieniem.")]
    public string Search(
        [Description("Szukany tekst")] string query,
        [Description(FolderDescription)] string? folder = null,
        [Description("Rozróżniaj wielkość liter")] bool caseSensitive = false,
        [Description("Numer strony wyniku, od 1")] int page = 1) => wiki.Use((store, _) =>
    {
        var needle = query.Trim().Normalize(NormalizationForm.FormC);
        if (needle.Length == 0)
        {
            throw new ScrivenerException("Parametr query nie może być pusty.");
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

        return Page(text.Insert(0, $"Trafień „{query}”: {hits}\n"), page);

        bool Matches(string value) => value.Normalize(NormalizationForm.FormC).Contains(needle, comparison);
    });

    /// <summary>Jeden nieczytelny plik nie może ukryć pozostałych artykułów.</summary>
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
        if (link is null)
        {
            return null;
        }

        if (session.Current is not { } project)
        {
            return $"powiązany z dokumentem {link.DocumentId}";
        }

        if (!string.Equals(project.Identifier, link.Project, StringComparison.OrdinalIgnoreCase))
        {
            return "powiązany z innym projektem";
        }

        return project.Items(includeTrash: true).FirstOrDefault(i => string.Equals(i.Id, link.DocumentId, StringComparison.OrdinalIgnoreCase)) is { } item
            ? $"powiązany z „{item.Path}”"
            : $"powiązany z dokumentem {link.DocumentId}, którego nie ma w projekcie";
    }

    private string Page(StringBuilder text, int page) => Paging.Page(text.ToString().TrimEnd(), page, options.Value.MaxResultChars);
}
