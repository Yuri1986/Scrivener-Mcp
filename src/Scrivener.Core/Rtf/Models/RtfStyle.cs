namespace Scrivener.Core.Rtf.Models;

public readonly record struct RtfStyle(bool Bold, bool Italic, string? Link, bool Annotation)
{
    /// <summary>Text in the "Code Span" style.</summary>
    public bool Code { get; init; }

    /// <summary>Key of an image to be written; always <c>null</c> in a document that was read.</summary>
    public string? Image { get; init; }
}