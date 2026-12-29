namespace Scrivener.Core.Rtf.Abstractions;

/// <summary>Compares RTF documents apart from their text.</summary>
public interface IRtfStructure
{
    /// <summary>
    /// Whether two documents differ only in their plain text and paragraph ends. Formatting, links, comment and footnote anchors, images,
    /// tables and Scrivener's markers must be the same, and every link or annotation that had text must still have some.
    /// </summary>
    bool IsSame(byte[] before, byte[] after);
}