namespace Scrivener.Core.Writing.Models;

/// <summary>Description of a change for the journal.</summary>
public sealed record ChangeRequest(
    string Tool, WriteOperation Operation, string DocumentId, string Document, string Field, string? Before, string? After, WikiState? Wiki = null);