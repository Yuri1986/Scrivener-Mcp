namespace Scrivener.Mcp.Tools;

public sealed record MetadataDefinitions(
    IReadOnlyList<string> Labels, IReadOnlyList<string> Statuses, IReadOnlyList<string> Keywords, IReadOnlyList<CustomField> CustomFields);