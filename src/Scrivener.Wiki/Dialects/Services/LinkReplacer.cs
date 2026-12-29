using System.Text;

using Scrivener.Wiki.Dialects.Models;

namespace Scrivener.Wiki.Dialects.Services;

public sealed class LinkReplacer
{
    /// <summary>Replaces the links for which <paramref name="replace"/> gives a new text. A link inside an already replaced one stays as it is.</summary>
    public string Replace(string body, IEnumerable<LinkMatch> links, Func<WikiLink, string, string?> replace)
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
}