namespace Scrivener.Mcp.Tools.Models;

public sealed record CustomField(string Title, string Type, IReadOnlyList<string> Options);