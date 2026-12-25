namespace Scrivener.Mcp.Tools.Models;

public sealed record MetadataDefinitions(
    IReadOnlyList<string> Labels, IReadOnlyList<string> Statuses, IReadOnlyList<string> Keywords, IReadOnlyList<CustomField> CustomFields);