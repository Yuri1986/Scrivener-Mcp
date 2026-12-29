using System.Collections.Immutable;

namespace Scrivener.Core.Rtf.Models;

/// <summary>Layout of a paragraph.</summary>
/// <param name="Format">Alignment, indents and spacing that differ from the default: RTF word → parameter.</param>
/// <param name="IsFixed">A list item or a table row, which cannot be split or joined by adding or removing a paragraph end.</param>
internal sealed record RtfLayout(ImmutableSortedDictionary<string, int> Format, bool IsFixed);