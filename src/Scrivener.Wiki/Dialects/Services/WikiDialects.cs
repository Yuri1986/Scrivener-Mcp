using System.Text;
using System.Text.RegularExpressions;

using Scrivener.Core.Common.Exceptions;
using Scrivener.Wiki.Dialects.Abstractions;
using Scrivener.Wiki.Dialects.Models;


namespace Scrivener.Wiki.Dialects.Services;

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