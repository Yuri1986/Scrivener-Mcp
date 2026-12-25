namespace Scrivener.Wiki.Synchronization.Models;

/// <summary>All differences of a linked pair.</summary>
/// <param name="Status">State of the pair.</param>
/// <param name="Version">Identifies the compared texts, so that a choice is never applied to other ones.</param>
/// <param name="Differences">In the order of the article, then its fields.</param>
public sealed record ArticleComparison(LinkStatus Status, string Version, IReadOnlyList<ArticleDifference> Differences);