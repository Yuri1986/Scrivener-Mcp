namespace Scrivener.Core.Rtf.Models;

/// <summary>
/// A paragraph, a whole code block or a whole table in Markdown. <c>Index</c> and <c>Last</c> are the numbers of the first and last
/// paragraph in <see cref="RtfDocument.Paragraphs"/>; -1 for a footnote.
/// </summary>
internal readonly record struct MarkdownLine(string Text, MarkdownLineKind Kind, int Index, int Last)
{
    public static string Separator(MarkdownLine previous, MarkdownLine next) => (previous.Kind, next.Kind) switch
    {
        (MarkdownLineKind.ListItem, MarkdownLineKind.ListItem) or (MarkdownLineKind.Note, MarkdownLineKind.Note) => "\n",
        (MarkdownLineKind.Quote, MarkdownLineKind.Quote) => "\n>\n",
        _ => "\n\n",
    };
}