namespace Scrivener.Wiki.Synchronization.Models;

/// <summary>Result of an exchange. <c>State</c> is the state of the pair before it, and <c>Difference</c> shows the changes of the article.</summary>
public sealed record SyncResult(SyncOutcome Outcome, LinkState State, string Document, string WikiPath, string Difference)
{
    /// <summary>The title of the article when the document has another one; the server does not change titles in the binder.</summary>
    public string? ArticleTitle { get; init; }
}
