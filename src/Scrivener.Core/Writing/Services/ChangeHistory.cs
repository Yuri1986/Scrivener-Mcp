using Scrivener.Core.Project.Services;
using Scrivener.Core.Writing.Abstractions;
using Scrivener.Core.Writing.Models;

namespace Scrivener.Core.Writing.Services;

/// <summary>What the journal says about a project's past changes.</summary>
public sealed class ChangeHistory
{
    private readonly IChangeStoreFactory _stores;

    public ChangeHistory(IChangeStoreFactory stores)
    {
        ArgumentNullException.ThrowIfNull(stores);

        _stores = stores;
    }

    /// <summary>Changes in this project, from the oldest.</summary>
    public IReadOnlyList<ChangeEntry> History(ScrivenerProject project) => _stores.Open(project).History(project.DirectoryPath);

    /// <summary>Markdown from the last page write that has not been undone; <c>null</c> when the server did not create the page.</summary>
    internal string? LastPageContent(ScrivenerProject project, string id)
    {
        var store = _stores.Open(project);
        return store.IsServerPage(WriteOperation.UpdatePage, id)
            ? store.Effective()
                .LastOrDefault(e => e.DocumentId == id && e.Operation is WriteOperation.CreatePage or WriteOperation.UpdatePage)?.After
            : null;
    }

    /// <summary>State after the document's last exchange with the wiki; <c>null</c> when the journal does not know it.</summary>
    public WikiState? LastExchange(ScrivenerProject project, string id) =>
        _stores.Open(project).EffectiveHistory(project.DirectoryPath).LastOrDefault(e => e.DocumentId == id && e.Wiki is not null)?.Wiki;

    /// <summary>
    /// States after all exchanges of the document, from the newest, also from before the project was moved to another folder.
    /// Copies of a project share a journal, so the caller must check that a state belongs to this one.
    /// </summary>
    public IEnumerable<WikiState> Exchanges(ScrivenerProject project, string id) =>
        _stores.Open(project).Effective().Where(e => e.DocumentId == id).Select(e => e.Wiki).OfType<WikiState>().Reverse();
}