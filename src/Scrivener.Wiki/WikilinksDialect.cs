using System.Text.RegularExpressions;

namespace Scrivener.Wiki;

/// <summary>Linki <c>[[Artykuł]]</c> i <c>[[Artykuł|tekst]]</c> oraz tagi <c>#tag</c> w treści. Zwykłe linki Markdown też działają.</summary>
public sealed partial class WikilinksDialect : IWikiDialect
{
    private readonly MarkdownDialect markdown = new();

    public string Name => "wikilinks";

    public IReadOnlyList<WikiLink> FindLinks(string body) => [.. Matches(MarkdownCode.Mask(body)).Select(m => m.Link), .. markdown.FindLinks(body)];

    public string ReplaceLinks(string body, Func<WikiLink, string, string?> replace)
    {
        var masked = MarkdownCode.Mask(body);
        return WikiDialects.Replace(body, Matches(masked).Concat(MarkdownDialect.Matches(masked)), replace);
    }

    public string WithText(string source, string text) => source.StartsWith("[[", StringComparison.Ordinal)
        ? $"{source[..^2].Split('|')[0].TrimEnd('\\')}|{text}]]"
        : markdown.WithText(source, text);

    /// <summary>Sama nazwa, jeśli prowadzi do tego artykułu, a w przeciwnym razie cała ścieżka.</summary>
    public string Write(string target, string text, string fromPath, IReadOnlyList<string> articles)
    {
        var path = target[..^".md".Length];
        var name = path[(path.LastIndexOf('/') + 1)..];
        var shortest = Resolve(new WikiLink(name, name), fromPath, articles) == target ? name : path;
        return shortest == text ? $"[[{shortest}]]" : $"[[{shortest}|{text}]]";
    }

    private static IEnumerable<(Match Match, WikiLink Link)> Matches(string masked) => LinkPattern().Matches(masked).Select(m =>
    {
        // Obsidian wymaga w tabelach zapisu \|, więc ukośnik nie należy do celu.
        var target = m.Groups["target"].Value.Trim().TrimEnd('\\');
        return (m, new WikiLink(target, m.Groups["text"].Success ? m.Groups["text"].Value.Trim() : target));
    });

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
