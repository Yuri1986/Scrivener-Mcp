namespace Scrivener.Wiki;

/// <summary>Link to a Scrivener document, stored in front matter under the <c>scrivener</c> key.</summary>
public sealed record ScrivenerLink(string Project, string DocumentId, string? LastSync, string? SyncHash);