using System.Text;
using System.Text.RegularExpressions;
using Scrivener.Core;

namespace Scrivener.Wiki;

/// <summary>Link to another article.</summary>
/// <param name="Target">Target exactly as in the content, without the anchor.</param>
/// <param name="Text">Displayed text.</param>
public sealed record WikiLink(string Target, string Text);

/// <summary>Syntax that depends on the wiki tool. A new dialect is a new class added to <see cref="WikiDialects"/>.</summary>
public interface IWikiDialect
{
    string Name { get; }

    /// <summary>Links to articles in the order of appearance; without embeds, web addresses and code.</summary>
    IReadOnlyList<WikiLink> FindLinks(string body);

    /// <summary>Replaces the same links that <see cref="FindLinks"/> finds. <paramref name="replace"/> gets the link and its source; <c>null</c> = no change.</summary>
    string ReplaceLinks(string body, Func<WikiLink, string, string?> replace);

    /// <summary>Replaces image embeds, on the terms of <see cref="ReplaceLinks"/>. <c>Text</c> is the caption or the size of the image.</summary>
    string ReplaceImages(string body, Func<WikiLink, string, string?> replace);

    /// <summary>Path of the embedded image; <c>null</c> when there is none.</summary>
    string? ResolveImage(WikiLink image, string fromPath, IReadOnlyList<string> images);

    /// <summary>The same link with another text.</summary>
    string WithText(string source, string text);

    /// <summary>Source of a new link to the article <paramref name="target"/>.</summary>
    string Write(string target, string text, string fromPath, IReadOnlyList<string> articles);

    /// <summary>Tags written in the content, without the <c>#</c>. Front matter tags are common to all dialects.</summary>
    IReadOnlyList<string> FindTags(string body);

    /// <summary>Path of the article the link leads to; <c>null</c> when there is none.</summary>
    string? Resolve(WikiLink link, string fromPath, IReadOnlyList<string> articles);
}

public static class WikiDialects
{
    private static readonly IWikiDialect[] All = [new MarkdownDialect(), new WikilinksDialect()];

    internal static string Replace(string body, IEnumerable<(Match Match, WikiLink Link)> links, Func<WikiLink, string, string?> replace)
    {
        var result = new StringBuilder();
        var position = 0;
        foreach (var (match, link) in links.OrderBy(l => l.Match.Index))
        {
            var source = body.Substring(match.Index, match.Length);
            if (match.Index >= position && replace(link, source) is { } text)
            {
                result.Append(body, position, match.Index - position).Append(text);
                position = match.Index + match.Length;
            }
        }

        return result.Append(body, position, body.Length - position).ToString();
    }

    public static IWikiDialect Get(string name) =>
        All.FirstOrDefault(d => string.Equals(d.Name, name.Trim(), StringComparison.OrdinalIgnoreCase))
        ?? throw new ScrivenerException($"Unknown wiki dialect: “{name}”. Available: {string.Join(", ", All.Select(d => d.Name))}.");
}
