namespace Scrivener.Core.Markdown.Models;

/// <summary>A document made from Markdown.</summary>
/// <param name="Rtf">The document's content.</param>
/// <param name="Styles">The content of <c>content.styles</c>; <c>null</c> when the document uses no styles.</param>
public sealed record MarkdownRtf(byte[] Rtf, byte[]? Styles);