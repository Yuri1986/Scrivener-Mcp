namespace Scrivener.Core.Markdown.Abstractions;

/// <summary>
/// The difference between the text in the file and what the document shows, e.g. a wiki link shown as an internal link.
/// </summary>
public interface IMarkdownView
{
    /// <summary>Markdown to show. Keeps the number and order of lines; applying it a second time changes nothing.</summary>
    string Show(string markdown);

    /// <summary>The form in which a changed paragraph is written to the file.</summary>
    /// <param name="shown">Paragraph from the document.</param>
    /// <param name="original">The paragraph as it was in the file before the change; <c>null</c> for a new paragraph.</param>
    string Restore(string shown, string? original);
}