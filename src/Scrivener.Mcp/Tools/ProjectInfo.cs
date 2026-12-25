namespace Scrivener.Mcp.Tools;

public sealed record ProjectInfo(string Name, string Path, string State, int ItemCount, IReadOnlyList<string> Warnings, string? Reminder);