using Scrivener.Core.Markdown.Models;
using Scrivener.Core.Rtf.Models;

namespace Scrivener.Core.Markdown.Abstractions;

/// <summary>Parser of the subset of Markdown the server writes to documents.</summary>
public interface IMarkdownParser
{
    /// <param name="markdown">Content.</param>
    /// <param name="sheet">Project styles. Code without its style stays literal, including the fence.</param>
    IReadOnlyList<MarkdownBlock> Parse(string markdown, StyleSheet sheet);

    /// <summary>Number of rows of the table that starts at the first line <paramref name="line"/> gives; 0 when it is not a table.</summary>
    int TableLength(Func<int, string?> line);

    /// <summary>The formatting inside one line. A code span without its style in <paramref name="sheet"/> stays literal.</summary>
    IReadOnlyList<RtfRun> Inline(string text, StyleSheet sheet);
}