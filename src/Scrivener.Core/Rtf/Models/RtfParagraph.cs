namespace Scrivener.Core.Rtf.Models;

public sealed record RtfParagraph(IReadOnlyList<RtfRun> Runs)
{
    public string Text => string.Concat(Runs.Select(r => r.Text)).TrimEnd();

    /// <summary>Bullet character or number shown before a list item; <c>null</c> outside a list.</summary>
    public string? ListMarker { get; init; }

    public int ListLevel { get; init; }

    /// <summary>Heading level from the Scrivener style, from 1; 0 = normal paragraph.</summary>
    public int HeadingLevel { get; init; }

    public bool IsQuote { get; init; }

    /// <summary>Paragraph in the "Code Block" style.</summary>
    public bool IsCode { get; init; }

    /// <summary>Table row. A tab ends each cell.</summary>
    public bool IsRow { get; init; }

    public bool IsLastRow { get; init; }
}