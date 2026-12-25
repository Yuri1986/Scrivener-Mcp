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
    string? UpdateCheckError);