using System.Text.RegularExpressions;

namespace Scrivener.Wiki;

/// <summary>Linki <c>[[Artykuł]]</c> i <c>[[Artykuł|tekst]]</c> oraz tagi <c>#tag</c> w treści. Zwykłe linki Markdown też działają.</summary>
public sealed partial class WikilinksDialect : IWikiDialect
{
    private readonly MarkdownDialect markdown = new();

    public string Name => "wikilinks";

    public IReadOnlyList<WikiLink> FindLinks(string body)
    {
        var links = LinkPattern().Matches(MarkdownCode.Mask(body)).Select(m =>
        {
            var target = m.Groups["target"].Value.Trim();
            return new WikiLink(target, m.Groups["text"].Success ? m.Groups["text"].Value.Trim() : target);
        });
        return [.. links, .. markdown.FindLinks(body)];
    }

    public IReadOnlyList<string> FindTags(string body) =>
        [.. TagPattern().Matches(MarkdownCode.Mask(body)).Select(m => m.Groups["tag"].Value.TrimEnd('/'))
            // Sama liczba, np. #12, nie jest tagiem.
            .Where(t => t.Any(char.IsLetter)).Distinct(StringComparer.OrdinalIgnoreCase)];

    /// <summary>Cel to nazwa artykułu z dowolnego folderu albo końcówka ścieżki. Przy kilku pasujących wygrywa najkrótsza ścieżka.</summary>
    public string? Resolve(WikiLink link, string fromPath, IReadOnlyList<string> articles)
    {
        var target = link.Target.TrimStart('/');
        var suffix = target.EndsWith(".md", StringComparison.OrdinalIgnoreCase) ? target : target + ".md";
        return articles
            .Where(a => string.Equals(a, suffix, StringComparison.OrdinalIgnoreCase) || a.EndsWith("/" + suffix, StringComparison.OrdinalIgnoreCase))
            .OrderBy(a => a.Count(c => c == '/')).ThenBy(a => a.Length).FirstOrDefault()
            ?? markdown.Resolve(link, fromPath, articles);
    }

    [GeneratedRegex(@"(?<!!)\[\[(?<target>[^\[\]|#\n]+)(?:#[^\[\]|\n]*)?(?:\|(?<text>[^\[\]\n]+))?\]\]")]
    private static partial Regex LinkPattern();

    [GeneratedRegex(@"(?<![^\s(,;])#(?<tag>[\p{L}\p{M}\p{N}_/-]+)")]
    private static partial Regex TagPattern();
}
