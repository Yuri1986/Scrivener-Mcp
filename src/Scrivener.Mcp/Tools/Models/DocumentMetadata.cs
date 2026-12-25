namespace Scrivener.Mcp.Tools.Models;

public sealed record DocumentMetadata(
    string Id,
    string Path,
    string Type,
    string? Label,
    string? Status,
    IReadOnlyList<string> Keywords,
    IReadOnlyDictionary<string, string> CustomMetadata,
    bool IncludeInCompile,
    string? Created,
    string? Modified,
    string Synopsis);