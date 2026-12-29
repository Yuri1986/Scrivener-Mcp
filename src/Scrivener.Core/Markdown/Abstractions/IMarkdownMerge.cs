using Scrivener.Core.Rtf.Models;

namespace Scrivener.Core.Markdown.Abstractions;

/// <summary>
/// Transfers changes between a document and its Markdown source, so that paragraphs the author did not change keep their original Markdown.
/// </summary>
public interface IMarkdownMerge
{
    string Apply(
        string markdown, RtfDocument document, IReadOnlyDictionary<string, DocumentComment> comments, StyleSheet styles,
        IMarkdownView? view = null);

    /// <summary>Fence of the code block that starts in this line; <c>null</c> when none starts.</summary>
    string? FenceOf(string line);

    /// <summary>Number of rows of the table that starts in line <paramref name="start"/>; 0 when it is not a table.</summary>
    int TableLength(IReadOnlyList<string> lines, int start);

    /// <summary>The content a document will have after <paramref name="markdown"/> is written to it.</summary>
    RtfDocument Render(string markdown, StyleSheet styles);
}