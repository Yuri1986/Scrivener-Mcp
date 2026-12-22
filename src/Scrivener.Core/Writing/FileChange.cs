namespace Scrivener.Core.Writing;

/// <summary>
/// Zmiana jednego pliku projektu. Ścieżka jest względna wobec folderu <c>.scriv</c> i ma ukośniki <c>/</c>.
/// <c>null</c> w treści oznacza brak pliku.
/// </summary>
public sealed record FileChange(string Path, byte[]? Before, byte[]? After);

/// <summary>Operacje, które <see cref="WritePolicy"/> potrafi dopuścić. Czego tu nie ma, tego serwer nie robi.</summary>
public enum WriteOperation
{
    SetSynopsis,
    AppendNote,
    SetMetadata,
    CreatePage,
    UpdatePage,
    ImportFromWiki,
    PullFromWiki,
}
