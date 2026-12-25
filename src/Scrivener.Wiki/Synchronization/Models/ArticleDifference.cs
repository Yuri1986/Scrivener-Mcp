namespace Scrivener.Wiki.Synchronization.Models;

/// <summary>One place in which the two sides differ. The author chooses a side for each.</summary>
/// <param name="Number">Number from 1, by which the author chooses.</param>
/// <param name="Part">What differs.</param>
/// <param name="Heading">The nearest heading above, for content; empty when there is none.</param>
/// <param name="Wiki">Version from the wiki; empty when it has nothing there.</param>
/// <param name="Scrivener">Version from Scrivener, in the syntax of the article; empty when it has nothing there.</param>
/// <param name="ChangedIn">Which side changed since the last exchange.</param>
public sealed record ArticleDifference(int Number, ArticlePart Part, string Heading, string Wiki, string Scrivener, ChangedIn ChangedIn);