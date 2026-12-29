namespace Scrivener.Wiki.Synchronization.Models;

/// <summary>What an exchange did.</summary>
public enum SyncOutcome
{
    /// <summary>Both sides match, so nothing was written.</summary>
    Unchanged,

    /// <summary>The document was written again to look better; its content did not change.</summary>
    Refreshed,

    /// <summary>The document was updated from the article.</summary>
    Updated,

    /// <summary>Both sides have changed, so nothing was overwritten.</summary>
    Conflict,

    /// <summary>Nothing was written; the difference shows what a push would change.</summary>
    Preview,

    /// <summary>The article was updated from the document.</summary>
    Written,

    /// <summary>One common version was written to both sides.</summary>
    Resolved,
}
