namespace Scrivener.Core.Model;

/// <summary>Snapshot treści dokumentu (docs/FORMAT.md, 4).</summary>
/// <param name="DocumentId">UUID dokumentu. Samego dokumentu może już nie być w binderze.</param>
/// <param name="Stamp">Nazwa pliku bez rozszerzenia: <c>yyyy-MM-dd-HH-mm-ss+hhmm</c>.</param>
/// <param name="Title">Tytuł z <c>index.xml</c>; <c>null</c>, gdy plik nie ma tam wpisu.</param>
/// <param name="HasFile">Czy istnieje plik z treścią.</param>
public sealed record DocumentSnapshot(string DocumentId, string Stamp, string? Title, bool HasFile)
{
    public string Id => $"{DocumentId}/{Stamp}";
}
