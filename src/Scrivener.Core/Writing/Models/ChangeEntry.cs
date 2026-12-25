namespace Scrivener.Core.Writing.Models;

/// <summary>One entry in the change journal.</summary>
public sealed record ChangeEntry
{
    public required string Id { get; init; }

    public required DateTimeOffset Time { get; init; }

    public required string Tool { get; init; }

    public required WriteOperation Operation { get; init; }

    public required string DocumentId { get; init; }

    public required string Document { get; init; }

    public required string Field { get; init; }

    public string? Before { get; init; }

    public string? After { get; init; }

    /// <summary>Full path of the project. A copy of a project has the same identifier but its own undo history.</summary>
    public required string Project { get; init; }

    /// <summary>Name of the subdirectory with copies of the files from before the change.</summary>
    public required string Backup { get; init; }

    public required IReadOnlyList<ChangedFile> Files { get; init; }

    public IReadOnlyList<string> CreatedDirectories { get; init; } = [];

    public IReadOnlyList<string> RemovedDirectories { get; init; } = [];

    public WikiState? Wiki { get; init; }

    /// <summary>ID of the undone change, if this entry is an undo.</summary>
    public string? Undoes { get; init; }
}