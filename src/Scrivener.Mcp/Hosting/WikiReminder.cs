using ModelContextProtocol;
using Scrivener.Core.Project;
using Scrivener.Wiki;

namespace Scrivener.Mcp.Hosting;

/// <summary>
/// Przypomnienia o drugiej stronie powiązania. Nic nie synchronizuje się samo, więc wynik zmiany mówi, że trzeba o tym powiedzieć autorowi.
/// </summary>
public sealed class WikiReminder(WikiSession wiki, WikiSync sync)
{
    /// <summary>Przypomnienie po zmianie dokumentu; <c>null</c>, gdy nie jest powiązany albo obie strony są zgodne.</summary>
    public string? For(ScrivenerProject project, string documentId)
    {
        var item = project.Items().FirstOrDefault(i => i.Id == documentId);
        return item is null || project.Definitions.WikiPath(item) is not { } path ? null : Safely(() =>
            wiki.Use(store => sync.Status(project, store, documentId, null)[0]) switch
            {
                { State: LinkState.Push } => $"Artykuł wiki {path} nie ma jeszcze tej wersji. Powiedz o tym autorowi i zaproponuj push_to_wiki.",
                { State: LinkState.Pull } => $"Artykuł wiki {path} jest nowszy niż dokument. Powiedz o tym autorowi i zaproponuj pull_from_wiki.",
                { State: LinkState.Conflict } => $"Dokument i artykuł wiki {path} mają różne zmiany. Powiedz o tym autorowi i zaproponuj porównanie przez push_to_wiki bez confirm.",
                { State: LinkState.Broken, Detail: var detail } => $"Powiązanie z artykułem wiki {path} jest zerwane: {detail}. Powiedz o tym autorowi.",
                _ => null,
            });
    }

    /// <summary>Pary czekające na wymianę w całym projekcie; <c>null</c>, gdy wszystkie są zgodne.</summary>
    public string? Pending(ScrivenerProject project) => !project.Items().Any(i => project.Definitions.WikiPath(i) is not null) ? null : Safely(() =>
    {
        var groups = wiki.Use(store => sync.LinkedDocuments(project, store))
            .Where(s => s.State != LinkState.Synced || s.IsOutdated).GroupBy(s => s.State).OrderBy(g => g.Key)
            .Select(g => $"{g.Key switch
            {
                LinkState.Synced => "wygląd do odświeżenia przez pull_from_wiki, np. linki",
                LinkState.Pull => "do pobrania z wiki",
                LinkState.Push => "do przeniesienia do wiki",
                LinkState.Conflict => "konflikty",
                _ => "zerwane powiązania",
            }}: {g.Count()}").ToList();
        return groups.Count == 0 ? null : $"Powiązania z wiki wymagają uwagi ({string.Join(", ", groups)}). Powiedz o tym autorowi. Szczegóły: link_status.";
    });

    /// <summary>Zmiana jest już zapisana, więc kłopot z wiki nie może zamienić jej wyniku w błąd.</summary>
    private static string? Safely(Func<string?> check)
    {
        try
        {
            return check();
        }
        catch (McpException e)
        {
            return $"Nie udało się sprawdzić powiązania z wiki: {e.Message}";
        }
    }
}
