using Scrivener.Core.Common.Exceptions;
using Scrivener.Core.Project.Services;
using Scrivener.Wiki.Synchronization.Models;
using Scrivener.Wiki.Synchronization.Services;


namespace Scrivener.Mcp.Hosting.Services;

/// <summary>
/// Reminders about the other side of a link. Nothing syncs by itself, so the result of a change says that the author must be told.
/// </summary>
public sealed class WikiReminder
{
    private readonly WikiSession _wiki;
    private readonly WikiLinks _links;

    public WikiReminder(WikiSession wiki, WikiLinks links)
    {
        ArgumentNullException.ThrowIfNull(wiki);
        ArgumentNullException.ThrowIfNull(links);

        _wiki = wiki;
        _links = links;
    }

    /// <summary>Reminder after a document change; <c>null</c> when it is not linked or both sides match.</summary>
    public string? For(ScrivenerProject project, string documentId)
    {
        var item = project.Items().FirstOrDefault(i => i.Id == documentId);
        return item is null || project.Definitions.WikiPath(item) is not { } path ? null : Safely(() =>
            _wiki.Use(store => _links.Status(project, store, documentId, null)[0]) switch
            {
                { State: LinkState.Push } => $"The wiki article {path} does not have this version yet. Tell the author and suggest push_to_wiki.",
                { State: LinkState.Pull } => $"The wiki article {path} is newer than the document. Tell the author and suggest pull_from_wiki.",
                { State: LinkState.Conflict } => $"The document and the wiki article {path} have different changes. Tell the author and list the differences with resolve_differences, so that they choose a side for each.",
                { State: LinkState.Broken, Detail: var detail } => $"The link to the wiki article {path} is broken: {detail}. Tell the author.",
                _ => null,
            });
    }

    /// <summary>Pairs waiting for an exchange in the whole project; <c>null</c> when all of them match.</summary>
    public string? Pending(ScrivenerProject project) => !project.Items().Any(i => project.Definitions.WikiPath(i) is not null) ? null : Safely(() =>
    {
        var groups = _wiki.Use(store => _links.LinkedDocuments(project, store))
            .Where(s => s.State != LinkState.Synced || s.IsOutdated).GroupBy(s => s.State).OrderBy(g => g.Key)
            .Select(g => $"{g.Key switch
            {
                LinkState.Synced => "look to be refreshed with pull_from_wiki, e.g. links",
                LinkState.Pull => "to pull from the wiki",
                LinkState.Push => "to push to the wiki",
                LinkState.Conflict => "conflicts",
                _ => "broken links",
            }}: {g.Count()}").ToList();
        return groups.Count == 0 ? null : $"Links to the wiki need attention ({string.Join(", ", groups)}). Tell the author. Details: link_status.";
    });

    /// <summary>The change is already written, so trouble with the wiki must not turn its result into an error.</summary>
    private static string? Safely(Func<string?> check)
    {
        try
        {
            return check();
        }
        catch (Exception e) when (e is ScrivenerException or IOException or UnauthorizedAccessException)
        {
            return $"Could not check the link to the wiki: {e.Message}";
        }
    }
}