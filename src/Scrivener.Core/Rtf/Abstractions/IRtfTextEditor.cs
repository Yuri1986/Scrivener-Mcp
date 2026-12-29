namespace Scrivener.Core.Rtf.Abstractions;

/// <summary>Changes the text of an existing RTF document in place.</summary>
public interface IRtfTextEditor
{
    /// <summary>
    /// Replaces a passage that occurs exactly once. Only the characters that differ change; the rest of the file stays byte for byte.
    /// Refuses when the change would touch something other than text, or when the formatting of the new text is unclear.
    /// </summary>
    /// <param name="rtf">File content.</param>
    /// <param name="find">Plain text of the passage; a line feed is a paragraph end.</param>
    /// <param name="replace">New plain text of the passage.</param>
    /// <returns>The new file content; <c>null</c> when the passage already reads like that, so there is nothing to change.</returns>
    byte[]? Replace(byte[] rtf, string find, string replace);
}