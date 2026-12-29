namespace Scrivener.Mcp.Tools.Models;

public sealed record ServerStatus(
    string Version,
    ProjectInfo? Project,
    bool AllowWrites,
    IReadOnlyList<string> ProjectRoots,
    string? WikiRoot,
    string WikiDialect,
    IReadOnlyList<string> WikiWarnings,
    IReadOnlyList<ChangeSummary> RecentChanges,
    string? Update,
    string? UpdateCheckError)
{
    /// <summary>Whether the text of the manuscript may be edited. Works only together with AllowWrites.</summary>
    public bool AllowManuscriptEdits { get; init; }
}