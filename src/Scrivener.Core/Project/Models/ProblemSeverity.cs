namespace Scrivener.Core.Project.Models;

public enum ProblemSeverity
{
    /// <summary>Something is missing or unreadable.</summary>
    Error,

    /// <summary>An inconsistency that does not have to mean data loss.</summary>
    Warning,
}