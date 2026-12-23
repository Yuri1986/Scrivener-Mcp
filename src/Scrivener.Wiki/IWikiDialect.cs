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

    /// <summary>Tagi wpisane w treści, bez znaku <c>#</c>. Tagi z front-matter są wspólne dla wszystkich dialektów.</summary>
    IReadOnlyList<string> FindTags(string body);

    /// <summary>Ścieżka artykułu, do którego prowadzi link; <c>null</c>, gdy takiego nie ma.</summary>
    string? Resolve(WikiLink link, string fromPath, IReadOnlyList<string> articles);
}

public static class WikiDialects
{
    private static readonly IWikiDialect[] All = [new MarkdownDialect(), new WikilinksDialect()];

    public static IWikiDialect Get(string name) =>
        All.FirstOrDefault(d => string.Equals(d.Name, name.Trim(), StringComparison.OrdinalIgnoreCase))
        ?? throw new ScrivenerException($"Nieznany dialekt wiki: „{name}”. Dostępne: {string.Join(", ", All.Select(d => d.Name))}.");
}
