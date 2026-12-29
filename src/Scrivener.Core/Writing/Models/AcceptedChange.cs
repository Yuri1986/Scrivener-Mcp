using Scrivener.Core.Project.Models;

namespace Scrivener.Core.Writing.Models;

/// <summary>A change that passed the policy and waits to be written: its files and the binder on both sides of it.</summary>
public sealed record AcceptedChange(IReadOnlyList<FileChange> Files, ScrivxContent Before, ScrivxContent After)
{
    /// <summary>Directories of the new documents, relative to the project.</summary>
    public IReadOnlyList<string> CreatedDirectories { get; init; } = [];

    /// <summary>Directories to remove after the files, relative to the project.</summary>
    public IReadOnlyList<string> RemovedDirectories { get; init; } = [];

    /// <summary>Identifier of the change this one undoes.</summary>
    public string? Undoes { get; init; }

    /// <summary>The change of the search index when it is already known, as in an undo that takes it from the backup; <c>null</c> = work it out.</summary>
    public FileChange? Index { get; init; }
}
