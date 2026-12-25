namespace Scrivener.Wiki.Synchronization.Models;

public enum LinkState
{
    Synced,

    /// <summary>Only the article has changed.</summary>
    Pull,

    /// <summary>Only the document has changed.</summary>
    Push,

    Conflict,

    /// <summary>One of the sides or the exchange history is missing.</summary>
    Broken,
}