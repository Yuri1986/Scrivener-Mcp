namespace Scrivener.Wiki.Synchronization.Models;

/// <summary>A push happens in two steps, because the wiki is the source of truth.</summary>
public enum PushStep
{
    /// <summary>Only show what would change.</summary>
    Preview,

    /// <summary>Write the article, after the author has agreed to the preview.</summary>
    Write,
}