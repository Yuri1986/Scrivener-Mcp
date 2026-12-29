using System.Collections.Immutable;

namespace Scrivener.Core.Rtf.Models;

/// <summary>One character as read from RTF, and the place in the source that wrote it.</summary>
/// <param name="Kind">What the character is.</param>
/// <param name="Value">The character. The end of a paragraph is a line feed.</param>
/// <param name="Start">Start of its code in the source.</param>
/// <param name="End">End of its code, with the fallback characters of <c>\uN</c>.</param>
/// <param name="Paragraph">Index of the paragraph.</param>
/// <param name="Format">Character formatting that differs from the default: RTF word → parameter.</param>
/// <param name="Link">Number of the field (link, comment or footnote) whose text this is; 0 = none.</param>
/// <param name="UnicodeSkip">How many fallback characters follow <c>\uN</c> here.</param>
internal sealed record RtfUnit(
    RtfUnitKind Kind, char Value, int Start, int End, int Paragraph, ImmutableSortedDictionary<string, int> Format, int Link, int UnicodeSkip)
{
    /// <summary>Number of the inline annotation; 0 = none.</summary>
    public int Annotation { get; init; }

    /// <summary>Number of the stretch of text in one paragraph style; 0 = no style.</summary>
    public int Style { get; init; }

    public bool IsWord => Kind == RtfUnitKind.Text && !char.IsWhiteSpace(Value);
}