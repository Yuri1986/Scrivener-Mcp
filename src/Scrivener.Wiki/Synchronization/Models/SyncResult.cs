namespace Scrivener.Wiki.Synchronization.Models;

/// <summary>Result of an exchange. <c>Difference</c> shows the changes of the article.</summary>
public sealed record SyncResult(string Outcome, string Document, string WikiPath, string Difference);