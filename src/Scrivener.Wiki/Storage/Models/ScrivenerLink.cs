namespace Scrivener.Wiki.Storage.Models;

/// <summary>Link to a Scrivener document, stored in front matter under the <c>scrivener</c> key.</summary>
public sealed record ScrivenerLink(string Project, string DocumentId, string? LastSync, string? SyncHash)
{
    /// <summary>Whether the link leads into the project with this identifier. Identifiers are compared without regard to case.</summary>
    public bool IsOfProject(string identifier) => string.Equals(Project, identifier, StringComparison.OrdinalIgnoreCase);

    /// <summary>Whether the link leads to this document of this project.</summary>
    public bool PointsTo(string projectIdentifier, string documentId) =>
        IsOfProject(projectIdentifier) && string.Equals(DocumentId, documentId, StringComparison.OrdinalIgnoreCase);
}
