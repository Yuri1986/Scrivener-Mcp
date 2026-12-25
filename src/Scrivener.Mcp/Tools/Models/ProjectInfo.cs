namespace Scrivener.Mcp.Tools.Models;

public sealed record ProjectInfo(string Name, string Path, string State, int ItemCount, IReadOnlyList<string> Warnings, string? Reminder);