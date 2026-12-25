namespace Scrivener.Mcp.Tools;

public sealed record CustomField(string Title, string Type, IReadOnlyList<string> Options);