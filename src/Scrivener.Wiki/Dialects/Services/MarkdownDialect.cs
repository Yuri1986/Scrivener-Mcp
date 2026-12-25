using System.Text.RegularExpressions;

using Scrivener.Core.IO.Abstractions;
using Scrivener.Wiki.Dialects.Abstractions;
using Scrivener.Wiki.Dialects.Models;


namespace Scrivener.Wiki.Dialects.Services;

/// <summary>Plain Markdown: <c>[text](path.md)</c> links, tags only in front matter.</summary>
public sealed partial class MarkdownDialect : IWikiDialect
{
    private readonly ICodeMask _mask;
    private readonly ILinkReplacer _replacer;
    private readonly IWikiPaths _paths;

    public MarkdownDialect(ICodeMask mask, ILinkReplacer replacer, IWikiPaths paths)
    {
        ArgumentNullException.ThrowIfNull(mask);
        ArgumentNullException.ThrowIfNull(replacer);
        ArgumentNullException.ThrowIfNull(paths);

        _mask = mask;
        _replacer = replacer;
        _paths = paths;
    }

    private const string Syntax =
        @"\[(?<text>[^\[\]\n]*)\]\((?:<(?<angle>[^<>\n]+)>|(?<plain>(?:[^\s()<>]|\([^\s()]*\))+))(?:\s+(?:""[^""\n]*""|'[^'\n]*'))?\)";

    public string Name => "markdown";

    public IReadOnlyList<WikiLink> FindLinks(string body) => [.. Matches(_mask.Mask(body)).Select(m => m.Link)];

    public string ReplaceLinks(string body, Func<WikiLink, string, string?> replace) =>
        _replacer.Replace(body, Matches(_mask.Mask(body)), replace);

    public string ReplaceImages(string body, Func<WikiLink, string, string?> replace) =>
        _replacer.Replace(body, ImageMatches(_mask.Mask(body)), replace);

    public string? ResolveImage(WikiLink image, string fromPath, IReadOnlyList<string> images) => Resolve(image, fromPath, images);

    public string WithText(string source, string text) => $"[{text}]{source[(source.IndexOf(']', StringComparison.Ordinal) + 1)..]}";

    public string Write(string target, string text, string fromPath, IReadOnlyList<string> articles)
    {
        // Path relative to the article's folder, written literally; spaces and parentheses require angle brackets.
        var from = fromPath.Split('/')[..^1];
        var to = target.Split('/');
        var common = from.Zip(to[..^1]).TakeWhile(p => string.Equals(p.First, p.Second, StringComparison.OrdinalIgnoreCase)).Count();
        var path = string.Join('/', Enumerable.Repeat("..", from.Length - common).Concat(to[common..])).Replace("%", "%25", StringComparison.Ordinal)
            .Replace("#", "%23", StringComparison.Ordinal);
        return $"[{text}]({(path.AsSpan().ContainsAny(" ()") ? $"<{path}>" : path)})";
    }

    internal static IEnumerable<LinkMatch> Matches(string masked) =>
        LinkPattern().Matches(masked).Select(Read).Where(l => l.Link.Target.EndsWith(".md", StringComparison.OrdinalIgnoreCase) && IsLocal(l.Link));

    internal IEnumerable<LinkMatch> ImageMatches(string masked) =>
        ImagePattern().Matches(masked).Select(Read).Where(l => _paths.IsImage(l.Link.Target) && IsLocal(l.Link));

    private static LinkMatch Read(Match match) => new(match, new WikiLink(
        TargetPath(match.Groups["angle"].Success ? match.Groups["angle"].Value : match.Groups["plain"].Value), match.Groups["text"].Value));

    private static bool IsLocal(WikiLink link) => !link.Target.Contains(':', StringComparison.Ordinal);

    public IReadOnlyList<string> FindTags(string body) => [];

    public string? Resolve(WikiLink link, string fromPath, IReadOnlyList<string> articles)
    {
        // Path relative to the article, or to the wiki directory when it starts with "/".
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

    [GeneratedRegex("!" + Syntax)]
    private static partial Regex ImagePattern();

    [GeneratedRegex("(?<!!)" + Syntax)]
    private static partial Regex LinkPattern();
}