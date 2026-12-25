using System.Text.RegularExpressions;

namespace Scrivener.Core.Text.Models;

/// <summary>The fence that opens a code block: three or more backticks or tildes.</summary>
public readonly partial record struct CodeFence(string Marker)
{
    /// <summary>The fence opened in this line; <c>null</c> when the line does not open one.</summary>
    public static CodeFence? Parse(string line) => Pattern().Match(line.TrimStart()) is { Success: true } match ? new CodeFence(match.Value) : null;

    [GeneratedRegex("^(?:`{3,}|~{3,})")]
    private static partial Regex Pattern();
}