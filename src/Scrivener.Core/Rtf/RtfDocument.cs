using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using Scrivener.Core.Text;

namespace Scrivener.Core.Rtf;

public readonly record struct RtfStyle(bool Bold, bool Italic, string? Link, bool Annotation)
{
    /// <summary>Text in the "Code Span" style.</summary>
    public bool Code { get; init; }

    /// <summary>Key of an image to be written; always <c>null</c> in a document that was read.</summary>
    public string? Image { get; init; }
}

public sealed record RtfRun(string Text, RtfStyle Style);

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

/// <summary>Comment or footnote from <c>content.comments</c>.</summary>
public sealed record DocumentComment(string Id, bool IsFootnote, string Text);

internal enum MarkdownLineKind
{
    Paragraph,
    ListItem,
    Quote,
    Code,
    Table,
    Note,
}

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

/// <summary>Content of a Scrivener RTF document as formatted paragraphs.</summary>
public sealed partial class RtfDocument
{
    /// <summary>Place of an image in the paragraph text.</summary>
    internal const char ImageCharacter = '\uFFFC';

    /// <summary>An image in the Markdown read from a document. The document does not store the file name.</summary>
    public const string ImageText = "![image]";

    private const string CommentScheme = "scrivcmt://";

    public static RtfDocument Empty { get; } = new([]);

    private RtfDocument(IReadOnlyList<RtfParagraph> paragraphs) => Paragraphs = paragraphs;

    public IReadOnlyList<RtfParagraph> Paragraphs { get; }

    /// <summary>Plain text: one paragraph per line, with annotations, without comments, footnotes and list markers.</summary>
    public string PlainText => string.Join('\n', Paragraphs.Select(p => p.Text.Replace(ImageCharacter.ToString(), "", StringComparison.Ordinal).TrimEnd())).TrimEnd();

    public int ImageCount => Paragraphs.Sum(p => p.Text.Count(c => c == ImageCharacter));

    /// <param name="rtf">File content.</param>
    /// <param name="styleOf">Meaning of the style with this number in <c>content.styles</c>.</param>
    public static RtfDocument Parse(ReadOnlySpan<byte> rtf, Func<int, StyleRole>? styleOf = null) =>
        new(ResolveMarkers(RtfReader.Read(rtf), styleOf ?? (_ => StyleRole.Other)));

    public string ToMarkdown(IReadOnlyDictionary<string, DocumentComment>? comments = null)
    {
        var body = new StringBuilder();
        MarkdownLine? previous = null;
        foreach (var line in MarkdownLines(comments))
        {
            body.Append(previous is { } last ? MarkdownLine.Separator(last, line) : "").Append(line.Text);
            previous = line;
        }

        return body.ToString();
    }

    /// <summary>Non-empty paragraphs in Markdown, followed by footnotes and comments.</summary>
    internal List<MarkdownLine> MarkdownLines(IReadOnlyDictionary<string, DocumentComment>? comments = null)
    {
        var lines = new List<MarkdownLine>();
        var notes = new List<string>();
        for (var i = 0; i < Paragraphs.Count; i++)
        {
            if (CodeEnd(i) is var end && end > i)
            {
                lines.Add(new MarkdownLine(Code(i, end), MarkdownLineKind.Code, i, end - 1));
                i = end - 1;
                continue;
            }

            if (TableEnd(i) is var tableEnd && tableEnd > i)
            {
                lines.Add(new MarkdownLine(Table(i, tableEnd, comments, notes), MarkdownLineKind.Table, i, tableEnd - 1));
                i = tableEnd - 1;
                continue;
            }

            var paragraph = Paragraphs[i];
            var line = new StringBuilder();
            // The bold of a whole heading comes from its style.
            foreach (var run in paragraph.HeadingLevel > 0 ? WithoutBold(paragraph.Runs) : paragraph.Runs)
            {
                AppendRun(line, run, comments, notes);
            }

            // In Markdown, a tab at the start of a paragraph would be a code block.
            var text = line.ToString().Trim();
            if (text.Length > 0)
            {
                var kind = paragraph switch
                {
                    { ListMarker: not null } => MarkdownLineKind.ListItem,
                    { IsQuote: true } => MarkdownLineKind.Quote,
                    _ => MarkdownLineKind.Paragraph,
                };
                lines.Add(new MarkdownLine(Prefix(paragraph) + text, kind, i, i));
            }
        }

        lines.AddRange(notes.Select((note, i) => new MarkdownLine($"[^{i + 1}]: {note}", MarkdownLineKind.Note, -1, -1)));
        return lines;
    }

    /// <summary>End of the table that starts in paragraph <paramref name="start"/>.</summary>
    private int TableEnd(int start)
    {
        var end = start;
        while (end < Paragraphs.Count && Paragraphs[end].IsRow)
        {
            if (Paragraphs[end++].IsLastRow)
            {
                break;
            }
        }

        return end;
    }

    private string Table(int start, int end, IReadOnlyDictionary<string, DocumentComment>? comments, List<string> notes)
    {
        var rows = Paragraphs.Skip(start).Take(end - start).Select(Cells).ToList();
        var columns = rows.Max(r => r.Count);
        // The first row is the header, so its bold is not emphasis.
        var lines = rows.Select((row, i) => "| " + string.Join(" | ", Enumerable.Range(0, columns)
            .Select(c => c < row.Count ? Cell(i == 0 ? WithoutBold(row[c]) : row[c]) : "")) + " |").ToList();
        lines.Insert(1, "|" + string.Concat(Enumerable.Repeat(" --- |", columns)));
        return string.Join('\n', lines);

        string Cell(IEnumerable<RtfRun> runs)
        {
            var text = new StringBuilder();
            foreach (var run in runs)
            {
                AppendRun(text, run, comments, notes);
            }

            return text.Replace('\n', ' ').ToString().Trim().Replace("|", "\\|", StringComparison.Ordinal);
        }
    }

    private static List<IReadOnlyList<RtfRun>> Cells(RtfParagraph row)
    {
        var cells = new List<IReadOnlyList<RtfRun>>();
        var cell = new RunBuilder();
        foreach (var (text, style) in row.Runs)
        {
            foreach (var c in text)
            {
                if (c == '\t')
                {
                    cells.Add(cell.Build());
                }
                else
                {
                    cell.Append(c, style);
                }
            }
        }

        return cells;
    }

    /// <summary>Without bold if it covers everything: it then comes from the role of the text, not from the author.</summary>
    private static IEnumerable<RtfRun> WithoutBold(IReadOnlyList<RtfRun> runs) =>
        runs.All(r => r.Style.Bold || r.Text.All(c => c == ImageCharacter || char.IsWhiteSpace(c))) ? runs.Select(r => r with { Style = r.Style with { Bold = false } }) : runs;

    /// <summary>End of the code block that starts in paragraph <paramref name="start"/>: in the "Code Block" style or fenced in the text.</summary>
    private int CodeEnd(int start)
    {
        if (Paragraphs[start].IsCode)
        {
            var end = start + 1;
            // An empty paragraph may have lost its style, but it does not split the code.
            for (var i = end; i < Paragraphs.Count && (Paragraphs[i].IsCode || Paragraphs[i].Text.Length == 0); i++)
            {
                end = Paragraphs[i].IsCode ? i + 1 : end;
            }

            return Paragraphs.Skip(start).Take(end - start).Any(p => p.Text.Length > 0) ? end : start;
        }

        if (Paragraphs[start] is { ListMarker: null, IsQuote: false, HeadingLevel: 0 } && MarkdownParser.FenceOf(Paragraphs[start].Text) is { } fence)
        {
            for (var i = start + 1; i < Paragraphs.Count; i++)
            {
                if (Paragraphs[i].Text.Trim() == fence)
                {
                    return i + 1;
                }
            }
        }

        return start;
    }

    private string Code(int start, int end)
    {
        var text = string.Join('\n', Paragraphs.Skip(start).Take(end - start).Select(p => p.Text));
        if (!Paragraphs[start].IsCode)
        {
            return text;
        }

        var fence = "```";
        while (text.Contains(fence, StringComparison.Ordinal))
        {
            fence += "`";
        }

        return $"{fence}\n{text.Trim('\n')}\n{fence}";
    }

    private static string Prefix(RtfParagraph paragraph) => paragraph switch
    {
        { ListMarker: { } marker } => new string(' ', paragraph.ListLevel * 4) + (char.IsAsciiDigit(marker[0]) ? marker : "-") + " ",
        { HeadingLevel: > 0 } => new string('#', Math.Min(paragraph.HeadingLevel, 6)) + " ",
        { IsQuote: true } => "> ",
        _ => "",
    };

    private static void AppendRun(
        StringBuilder line, RtfRun run, IReadOnlyDictionary<string, DocumentComment>? comments, List<string> notes)
    {
        var (text, style) = run;
        var core = text.Trim();
        if (core.Length == 0)
        {
            line.Append(text);
            return;
        }

        var start = text.IndexOf(core, StringComparison.Ordinal);
        var mark = (style.Bold ? "**" : "") + (style.Italic ? "*" : "");
        var formatted = mark + (style.Code ? CodeSpan(core) : core.Replace("*", "\\*", StringComparison.Ordinal)) + new string([.. mark.Reverse()]);
        if (style.Annotation)
        {
            formatted = $"[Annotation: {formatted}]";
        }

        if (style.Link?.StartsWith(CommentScheme, StringComparison.Ordinal) == true)
        {
            if (comments?.GetValueOrDefault(style.Link[CommentScheme.Length..]) is { } comment)
            {
                notes.Add((comment.IsFootnote ? "Footnote: " : "Comment: ") + comment.Text.ReplaceLineEndings(" "));
                formatted += $"[^{notes.Count}]";
            }
        }
        else if (style.Link is not null)
        {
            formatted = $"[{formatted}]({style.Link})";
        }

        formatted = formatted.Replace(ImageCharacter.ToString(), ImageText, StringComparison.Ordinal);
        line.Append(text, 0, start).Append(formatted).Append(text, start + core.Length, text.Length - start - core.Length);
    }

    private static string CodeSpan(string text)
    {
        var ticks = "`";
        while (text.Contains(ticks, StringComparison.Ordinal))
        {
            ticks += "`";
        }

        var space = text[0] == '`' || text[^1] == '`' ? " " : "";
        return ticks + space + text + space + ticks;
    }

    /// <summary>
    /// Turns Scrivener's text markers into a style. A marker may be split between RTF groups, so it is searched for in the assembled
    /// paragraph text. An annotation or a style can span several paragraphs, and Scrivener often opens a style already at the end of the
    /// previous paragraph, so what counts is the style of the text, not the position of the marker.
    /// </summary>
    private static List<RtfParagraph> ResolveMarkers(IReadOnlyList<RtfParagraph> source, Func<int, StyleRole> styleOf)
    {
        var result = new List<RtfParagraph>(source.Count);
        var inAnnotation = false;
        var openHeading = 0;
        var openStyle = StyleRole.Other;
        var inCode = false;
        foreach (var paragraph in source)
        {
            var text = string.Concat(paragraph.Runs.Select(r => r.Text));
            var styles = paragraph.Runs.SelectMany(r => Enumerable.Repeat(r.Style, r.Text.Length)).ToArray();
            var runs = new RunBuilder();
            var position = 0;
            var heading = 0;
            var style = StyleRole.Other;
            var hasText = false;
            foreach (Match marker in Markers().Matches(text))
            {
                Copy(position, marker.Index);
                position = marker.Index + marker.Length;
                if (marker.Groups["style"].Success)
                {
                    var closes = marker.Value[1] == '!';
                    var number = int.Parse(marker.Groups["number"].ValueSpan, CultureInfo.InvariantCulture);
                    if (marker.Groups["style"].Value == "H")
                    {
                        openHeading = closes ? 0 : number;
                    }
                    else if (marker.Groups["style"].Value == "Ps")
                    {
                        openStyle = closes ? StyleRole.Other : styleOf(number);
                        // An empty line of code has only markers.
                        style = hasText || openStyle == StyleRole.Other ? style : openStyle;
                    }
                    else if (marker.Groups["style"].Value == "Cs")
                    {
                        inCode = !closes && styleOf(number) == StyleRole.CodeSpan;
                    }
                }
                else
                {
                    inAnnotation = marker.Groups["start"].Success;
                }
            }

            Copy(position, text.Length);
            if (!hasText && style == StyleRole.Other)
            {
                style = openStyle;
            }

            result.Add(paragraph with { Runs = runs.Build(), HeadingLevel = heading, IsQuote = style == StyleRole.Quote, IsCode = style == StyleRole.Code });

            void Copy(int from, int to)
            {
                if (!hasText && !string.IsNullOrWhiteSpace(text[from..to]))
                {
                    (hasText, style, heading) = (true, openStyle, openHeading);
                }

                for (var i = from; i < to; i++)
                {
                    runs.Append(text[i], styles[i] with { Annotation = inAnnotation, Code = inCode });
                }
            }
        }

        while (result.Count > 0 && result[^1].Text.Length == 0)
        {
            result.RemoveAt(result.Count - 1);
        }

        return result;
    }

    // Scr_H is the heading level and Scr_Ps the style number from content.styles (docs/FORMAT.md, 3.2). Other styles are skipped.
    [GeneratedRegex(@"(?<start>\{\\Scrv_annot(?:\s*\\color=\{[^}]*\})?\s*\\text=)|(?<end>\s?\\end_Scrv_annot\})|<!?\$Scr_(?<style>\w+)::(?<number>\d{1,9})>")]
    private static partial Regex Markers();
}

/// <summary>Joins consecutive characters of the same style.</summary>
internal sealed class RunBuilder
{
    private readonly List<RtfRun> runs = [];
    private readonly StringBuilder text = new();
    private RtfStyle style;

    public int Length => runs.Count + text.Length;

    public void Append(char value, RtfStyle valueStyle)
    {
        if (valueStyle != style)
        {
            Flush();
            style = valueStyle;
        }

        text.Append(value);
    }

    public IReadOnlyList<RtfRun> Build()
    {
        Flush();
        RtfRun[] built = [.. runs];
        runs.Clear();
        return built;
    }

    private void Flush()
    {
        if (text.Length > 0)
        {
            runs.Add(new RtfRun(text.ToString(), style));
            text.Clear();
        }
    }
}
