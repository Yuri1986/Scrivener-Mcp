namespace Scrivener.Core.Rtf.Models;

internal enum RtfUnitKind
{
    /// <summary>A character of the text.</summary>
    Text,

    /// <summary>End of a paragraph.</summary>
    Break,

    /// <summary>A character of one of Scrivener's markers, which Scrivener does not show.</summary>
    Marker,

    /// <summary>An image, the end of a table cell or row, a page break. An edit of the text must not remove it.</summary>
    Object,
}