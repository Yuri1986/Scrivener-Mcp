namespace Scrivener.Wiki;

/// <summary>Odczyt artykułów. Zapis idzie przez <see cref="Core.Writing.ProjectWriter"/>, razem ze zmianą projektu. Ścieżki są względne, z ukośnikami <c>/</c> i rozszerzeniem <c>.md</c>.</summary>
public interface IWikiStore
{
    IWikiDialect Dialect { get; }

    /// <summary>Ścieżki wszystkich artykułów, posortowane.</summary>
    IReadOnlyList<string> List();

    /// <summary>Ścieżki obrazów PNG i JPEG.</summary>
    IReadOnlyList<string> Images();

    /// <summary>Zawartość obrazu; <c>null</c>, gdy pliku nie można odczytać albo jest większy niż <paramref name="maxBytes"/>.</summary>
    byte[]? ReadImage(string path, long maxBytes);

    bool Exists(string path);

    WikiArticle Read(string path);
}
