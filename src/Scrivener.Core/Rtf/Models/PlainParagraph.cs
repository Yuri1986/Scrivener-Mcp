namespace Scrivener.Core.Rtf.Models;

/// <summary>Paragraph of plain text to append to a document.</summary>
public readonly record struct PlainParagraph(string Text, bool Bold = false);