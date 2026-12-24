namespace Scrivener.Wiki;

/// <summary>Odczyt artykułów. Zapis idzie przez <see cref="Core.Writing.ProjectWriter"/>, razem ze zmianą projektu. Ścieżki są względne, z ukośnikami <c>/</c> i rozszerzeniem <c>.md</c>.</summary>
public interface IWikiStore
{
    IWikiDialect Dialect { get; }

    /// <summary>Ścieżki wszystkich artykułów, posortowane.</summary>
    IReadOnlyList<string> List();

    bool Exists(string path);

    WikiArticle Read(string path);
}
