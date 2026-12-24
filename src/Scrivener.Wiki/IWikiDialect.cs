using System.Text;
using System.Text.RegularExpressions;
using Scrivener.Core;

namespace Scrivener.Wiki;

/// <summary>Link do innego artykułu.</summary>
/// <param name="Target">Cel dosłownie z treści, bez kotwicy.</param>
/// <param name="Text">Wyświetlany tekst.</param>
public sealed record WikiLink(string Target, string Text);

/// <summary>Składnia zależna od narzędzia wiki. Nowy dialekt to nowa klasa dodana do <see cref="WikiDialects"/>.</summary>
public interface IWikiDialect
{
    string Name { get; }

    /// <summary>Linki do artykułów w kolejności wystąpienia; bez osadzeń, adresów internetowych i kodu.</summary>
    IReadOnlyList<WikiLink> FindLinks(string body);

    /// <summary>Zastępuje te same linki, które znajduje <see cref="FindLinks"/>. <paramref name="replace"/> dostaje link i jego zapis; <c>null</c> = bez zmian.</summary>
    string ReplaceLinks(string body, Func<WikiLink, string, string?> replace);

    /// <summary>Zastępuje osadzenia obrazów, na zasadach <see cref="ReplaceLinks"/>. <c>Text</c> to opis albo rozmiar obrazu.</summary>
    string ReplaceImages(string body, Func<WikiLink, string, string?> replace);

    /// <summary>Ścieżka osadzonego obrazu; <c>null</c>, gdy go nie ma.</summary>
    string? ResolveImage(WikiLink image, string fromPath, IReadOnlyList<string> images);

    /// <summary>Ten sam link z innym tekstem.</summary>
    string WithText(string source, string text);

    /// <summary>Zapis nowego linku do artykułu <paramref name="target"/>.</summary>
    string Write(string target, string text, string fromPath, IReadOnlyList<string> articles);

    /// <summary>Tagi wpisane w treści, bez znaku <c>#</c>. Tagi z front-matter są wspólne dla wszystkich dialektów.</summary>
    IReadOnlyList<string> FindTags(string body);

    /// <summary>Ścieżka artykułu, do którego prowadzi link; <c>null</c>, gdy takiego nie ma.</summary>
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
        ?? throw new ScrivenerException($"Nieznany dialekt wiki: „{name}”. Dostępne: {string.Join(", ", All.Select(d => d.Name))}.");
}
