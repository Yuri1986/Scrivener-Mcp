namespace Scrivener.Wiki;

/// <summary>Magazyn artykułów. Ścieżki są względne, z ukośnikami <c>/</c> i rozszerzeniem <c>.md</c>.</summary>
public interface IWikiStore
{
    /// <summary>Ścieżki wszystkich artykułów, posortowane.</summary>
    IReadOnlyList<string> List();

    WikiArticle Read(string path);
}
