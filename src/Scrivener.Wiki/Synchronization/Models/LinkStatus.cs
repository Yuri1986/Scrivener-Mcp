namespace Scrivener.Wiki.Synchronization.Models;

/// <summary>State of one pair. <c>DocumentId</c> is <c>null</c> when the article points to a document that does not exist.</summary>
public sealed record LinkStatus(LinkState State, string? DocumentId, string Document, string WikiPath, string Detail)
{
    /// <summary>The content matches, but a pull will show it better, e.g. with a clickable link to a recently imported article.</summary>
    public bool IsOutdated { get; init; }
}