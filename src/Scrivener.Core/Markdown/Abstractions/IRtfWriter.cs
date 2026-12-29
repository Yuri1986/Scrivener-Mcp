using Scrivener.Core.Markdown.Models;
using Scrivener.Core.Rtf.Models;

namespace Scrivener.Core.Markdown.Abstractions;

/// <summary>Creates RTF laid out like Scrivener's (docs/FORMAT.md, 3.2) and appends to existing RTF, keeping its content byte for byte.</summary>
public interface IRtfWriter
{
    /// <summary>
    /// Appends paragraphs at the end of a document. When there is no document, creates one with the header (fonts, colors, page)
    /// copied from <paramref name="headerSource"/>.
    /// </summary>
    byte[] Append(byte[]? document, byte[]? headerSource, IEnumerable<PlainParagraph> paragraphs);

    /// <summary>Turns Markdown into a new document with the header copied from <paramref name="headerSource"/>.</summary>
    MarkdownRtf FromMarkdown(string markdown, byte[]? headerSource, StyleSheet sheet, Func<string, RtfImage?>? images = null);
}