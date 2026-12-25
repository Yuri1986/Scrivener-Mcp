namespace Scrivener.Core.Rtf.Models;

/// <summary>
/// A project style from <c>Files/styles.xml</c> with what is needed to write a paragraph: the paragraph's RTF codes and the font size
/// in half-points (<c>null</c> when the style does not change the font). <c>Font</c> is the typeface, if the style sets one.
/// </summary>
public sealed record TextStyle(string Id, string Name, string ParagraphCodes, int? FontSize, bool Bold, bool Italic, int HeadingLevel, string? Font);