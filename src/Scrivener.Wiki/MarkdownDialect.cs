using System.Text.RegularExpressions;

namespace Scrivener.Wiki;

/// <summary>Zwykły Markdown: linki <c>[tekst](ścieżka.md)</c>, tagi tylko we front-matter.</summary>
public sealed partial class MarkdownDialect : IWikiDialect
{
    public string Name => "markdown";

    public IReadOnlyList<WikiLink> FindLinks(string body) =>
        [.. LinkPattern().Matches(MarkdownCode.Mask(body))
            .Select(m => new WikiLink(TargetPath(m.Groups["angle"].Success ? m.Groups["angle"].Value : m.Groups["plain"].Value), m.Groups["text"].Value))
            .Where(l => l.Target.EndsWith(".md", StringComparison.OrdinalIgnoreCase) && !l.Target.Contains(':', StringComparison.Ordinal))];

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
