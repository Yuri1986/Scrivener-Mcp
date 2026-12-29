namespace Scrivener.Core.Writing.Models;

/// <summary>Description of a change for the journal.</summary>
public sealed record ChangeRequest(
    string Tool, WriteOperation Operation, string DocumentId, string Document, string Field, string? Before, string? After, WikiState? Wiki = null)
{
    /// <summary>What the operation reports. <paramref name="entry"/> is <c>null</c> when the project was already in the requested state.</summary>
    public EditResult Result(ChangeEntry? entry) => new(Document, Field, Before ?? "", After ?? "", entry, []);
}