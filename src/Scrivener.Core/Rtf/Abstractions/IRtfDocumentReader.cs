using Scrivener.Core.Rtf.Models;

namespace Scrivener.Core.Rtf.Abstractions;

/// <summary>Reads a Scrivener RTF file into formatted paragraphs.</summary>
public interface IRtfDocumentReader
{
    /// <param name="rtf">File content.</param>
    /// <param name="styleOf">Meaning of the style with this number in <c>content.styles</c>.</param>
    RtfDocument Read(ReadOnlySpan<byte> rtf, Func<int, StyleRole>? styleOf = null);
}