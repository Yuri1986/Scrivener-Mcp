using Scrivener.Wiki.Dialects.Models;

namespace Scrivener.Wiki.Dialects.Abstractions;

public interface ILinkReplacer
{
    /// <summary>Replaces the links for which <paramref name="replace"/> gives a new text. A link inside an already replaced one stays as it is.</summary>
    string Replace(string body, IEnumerable<LinkMatch> links, Func<WikiLink, string, string?> replace);
}