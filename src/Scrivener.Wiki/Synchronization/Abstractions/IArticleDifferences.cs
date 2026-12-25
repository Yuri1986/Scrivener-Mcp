using Scrivener.Core.Writing.Models;
using Scrivener.Wiki.Storage.Models;
using Scrivener.Wiki.Synchronization.Models;

namespace Scrivener.Wiki.Synchronization.Abstractions;

/// <summary>Splits two versions of an article into numbered differences and joins them again by the author's choices.</summary>
public interface IArticleDifferences
{
    IReadOnlyList<ArticleDifference> Between(WikiArticle wiki, WikiArticle scrivener, WikiState last);

    /// <summary>The article from the wiki with the chosen differences taken from Scrivener. <paramref name="choices"/> has every number.</summary>
    WikiArticle Merge(WikiArticle wiki, WikiArticle scrivener, WikiState last, IReadOnlyDictionary<int, ArticleSide> choices);
}