using System.Text.RegularExpressions;

using Scrivener.Core.IO.Abstractions;
using Scrivener.Core.IO.Services;
using Scrivener.Wiki.Dialects.Abstractions;
using Scrivener.Wiki.Dialects.Models;


namespace Scrivener.Wiki.Dialects.Services;

/// <summary><c>[[Article]]</c> and <c>[[Article|text]]</c> links and <c>#tag</c> tags in the content. Ordinary Markdown links work too.</summary>
public sealed partial class WikilinksDialect : IWikiDialect
{
    private readonly MarkdownDialect _markdown;
    private readonly ICodeMask _mask;
    private readonly ILinkReplacer _replacer;
    private readonly IWikiPaths _paths;

    public WikilinksDialect(MarkdownDialect markdown, ICodeMask mask, ILinkReplacer replacer, IWikiPaths paths)
    {
        ArgumentNullException.ThrowIfNull(markdown);
        ArgumentNullException.ThrowIfNull(mask);
        ArgumentNullException.ThrowIfNull(replacer);
        ArgumentNullException.ThrowIfNull(paths);

        _markdown = markdown;
        _mask = mask;
        _replacer = replacer;
        _paths = paths;
    }

    public string Name => "wikilinks";

    public IReadOnlyList<WikiLink> FindLinks(string body) => [.. Matches(_mask.Mask(body)).Select(m => m.Link), .. _markdown.FindLinks(body)];

    public string ReplaceLinks(string body, Func<WikiLink, string, string?> replace)
    {
        var masked = _mask.Mask(body);
        return _replacer.Replace(body, Matches(masked).Concat(_markdown.Matches(masked)), replace);
    }

    public string ReplaceImages(string body, Func<WikiLink, string, string?> replace)
    {
        var masked = _mask.Mask(body);
        return _replacer.Replace(
            body, Matches(masked, ImagePattern()).Where(m => _paths.IsImage(m.Link.Target)).Concat(_markdown.ImageMatches(masked)), replace);
    }

    public string? ResolveImage(WikiLink image, string fromPath, IReadOnlyList<string> images) =>
        BySuffix(image.Target.TrimStart('/'), images) ?? _markdown.ResolveImage(image, fromPath, images);

    public string WithText(string source, string text) => source.StartsWith("[[", StringComparison.Ordinal)
        ? $"{source[..^2].Split('|')[0].TrimEnd('\\')}|{text}]]"
        : _markdown.WithText(source, text);

    /// <summary>The name alone if it leads to this article, otherwise the whole path.</summary>
    public string Write(string target, string text, string fromPath, IReadOnlyList<string> articles)
    {
        var path = target[..^WikiPaths.Extension.Length];
        var name = path[(path.LastIndexOf('/') + 1)..];
        var shortest = Resolve(new WikiLink(name, name), fromPath, articles) == target ? name : path;
        return shortest == text ? $"[[{shortest}]]" : $"[[{shortest}|{text}]]";
    }

    private static IEnumerable<LinkMatch> Matches(string masked, Regex? pattern = null) => (pattern ?? LinkPattern()).Matches(masked).Select(m =>
    {
        // In tables Obsidian requires the form \|, so the backslash does not belong to the target.
        var target = m.Groups["target"].Value.Trim().TrimEnd('\\');
        return new LinkMatch(m, new WikiLink(target, m.Groups["text"].Success ? m.Groups["text"].Value.Trim() : target));
    });

    public IReadOnlyList<string> FindTags(string body) =>
        [.. TagPattern().Matches(_mask.Mask(body)).Select(m => m.Groups["tag"].Value.TrimEnd('/'))
            // A number alone, e.g. #12, is not a tag.
            .Where(t => t.Any(char.IsLetter)).Distinct(StringComparer.OrdinalIgnoreCase)];

    /// <summary>The target is the name of an article from any folder or the end of a path. When several match, the shortest path wins.</summary>
    public string? Resolve(WikiLink link, string fromPath, IReadOnlyList<string> articles)
    {
        var target = link.Target.TrimStart('/');
        var suffix = _paths.IsArticle(target) ? target : target + WikiPaths.Extension;
        return BySuffix(suffix, articles) ?? _markdown.Resolve(link, fromPath, articles);
    }

    private static string? BySuffix(string suffix, IReadOnlyList<string> files) => files
        .Where(a => string.Equals(a, suffix, StringComparison.OrdinalIgnoreCase) || a.EndsWith("/" + suffix, StringComparison.OrdinalIgnoreCase))
        .OrderBy(a => a.Count(c => c == '/')).ThenBy(a => a.Length).FirstOrDefault();

    private const string Syntax = @"\[\[(?<target>[^\[\]|#\n]+)(?:#[^\[\]|\n]*)?(?:\|(?<text>[^\[\]\n]+))?\]\]";

    [GeneratedRegex("!" + Syntax)]
    private static partial Regex ImagePattern();

    [GeneratedRegex("(?<!!)" + Syntax)]
    private static partial Regex LinkPattern();

    [GeneratedRegex(@"(?<![^\s(,;])#(?<tag>[\p{L}\p{M}\p{N}_/-]+)")]
    private static partial Regex TagPattern();
}