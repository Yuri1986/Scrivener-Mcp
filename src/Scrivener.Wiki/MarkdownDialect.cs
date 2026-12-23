using System.Text.RegularExpressions;

namespace Scrivener.Wiki;

/// <summary>Zwykły Markdown: linki <c>[tekst](ścieżka.md)</c>, tagi tylko we front-matter.</summary>
public sealed partial class MarkdownDialect : IWikiDialect
{
    public string Name => "markdown";

    public IReadOnlyList<WikiLink> FindLinks(string body) => [.. Matches(MarkdownCode.Mask(body)).Select(m => m.Link)];

    public string ReplaceLinks(string body, Func<WikiLink, string, string?> replace) =>
        WikiDialects.Replace(body, Matches(MarkdownCode.Mask(body)), replace);

    public string WithText(string source, string text) => $"[{text}]{source[(source.IndexOf(']', StringComparison.Ordinal) + 1)..]}";

    public string Write(string target, string text, string fromPath, IReadOnlyList<string> articles)
    {
        // Ścieżka względna wobec folderu artykułu, zapisana dosłownie; spacje i nawiasy wymagają nawiasów ostrych.
        var from = fromPath.Split('/')[..^1];
        var to = target.Split('/');
        var common = from.Zip(to[..^1]).TakeWhile(p => string.Equals(p.First, p.Second, StringComparison.OrdinalIgnoreCase)).Count();
        var path = string.Join('/', Enumerable.Repeat("..", from.Length - common).Concat(to[common..])).Replace("%", "%25", StringComparison.Ordinal)
            .Replace("#", "%23", StringComparison.Ordinal);
        return $"[{text}]({(path.AsSpan().ContainsAny(" ()") ? $"<{path}>" : path)})";
    }

    internal static IEnumerable<(Match Match, WikiLink Link)> Matches(string masked) => LinkPattern().Matches(masked)
        .Select(m => (m, new WikiLink(TargetPath(m.Groups["angle"].Success ? m.Groups["angle"].Value : m.Groups["plain"].Value), m.Groups["text"].Value)))
        .Where(l => l.Item2.Target.EndsWith(".md", StringComparison.OrdinalIgnoreCase) && !l.Item2.Target.Contains(':', StringComparison.Ordinal));

    public IReadOnlyList<string> FindTags(string body) => [];

    public string? Resolve(WikiLink link, string fromPath, IReadOnlyList<string> articles)
    {
        // Ścieżka względna wobec artykułu, a zaczynająca się od „/” wobec katalogu wiki.
        var segments = new List<string>(link.Target.StartsWith('/') ? [] : fromPath.Split('/')[..^1]);
        foreach (var segment in link.Target.Split('/', StringSplitOptions.RemoveEmptyEntries).Where(s => s != "."))
        {
            if (segment != "..")
            {
                segments.Add(segment);
            }
            else if (segments.Count == 0)
            {
                return null;
            }
            else
            {
                segments.RemoveAt(segments.Count - 1);
            }
        }

        var path = string.Join('/', segments);
        return articles.FirstOrDefault(a => string.Equals(a, path, StringComparison.OrdinalIgnoreCase));
    }

    private static string TargetPath(string target) => Uri.UnescapeDataString(target.Split('#')[0]);

    [GeneratedRegex(@"(?<!!)\[(?<text>[^\[\]\n]*)\]\((?:<(?<angle>[^<>\n]+)>|(?<plain>(?:[^\s()<>]|\([^\s()]*\))+))(?:\s+(?:""[^""\n]*""|'[^'\n]*'))?\)")]
    private static partial Regex LinkPattern();
}
