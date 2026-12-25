namespace Scrivener.Core.Project.Models;

/// <summary>Snapshot of a document's content (docs/FORMAT.md, 4).</summary>
/// <param name="DocumentId">Document UUID. The document itself may no longer be in the binder.</param>
/// <param name="Stamp">File name without the extension: <c>yyyy-MM-dd-HH-mm-ss+hhmm</c>.</param>
/// <param name="Title">Title from <c>index.xml</c>; <c>null</c> when the file has no entry there.</param>
/// <param name="HasFile">Whether the content file exists.</param>
public sealed record DocumentSnapshot(string DocumentId, string Stamp, string? Title, bool HasFile)
{
    public string Id => $"{DocumentId}/{Stamp}";
}