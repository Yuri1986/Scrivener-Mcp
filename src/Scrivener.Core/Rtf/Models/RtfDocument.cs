using System.Text;

using Scrivener.Core.Text.Models;

namespace Scrivener.Core.Rtf.Models;

/// <summary>Content of a Scrivener RTF document as formatted paragraphs.</summary>
public sealed partial class RtfDocument
{
    /// <summary>Place of an image in the paragraph text.</summary>
    internal const char ImageCharacter = '\uFFFC';

    /// <summary>An image in the Markdown read from a document. The document does not store the file name.</summary>
    public const string ImageText = "![image]";

    private const string CommentScheme = "scrivcmt://";

    public static RtfDocument Empty { get; } = new([]);

    public RtfDocument(IReadOnlyList<RtfParagraph> paragraphs) => Paragraphs = paragraphs;

    public IReadOnlyList<RtfParagraph> Paragraphs { get; }

    /// <summary>Plain text: one paragraph per line, with annotations, without comments, footnotes and list markers.</summary>
    public string PlainText => string.Join('\n', Paragraphs.Select(p => p.Text.Replace(ImageCharacter.ToString(), "", StringComparison.Ordinal).TrimEnd())).TrimEnd();

    public int ImageCount => Paragraphs.Sum(p => p.Text.Count(c => c == ImageCharacter));

    public string ToMarkdown(IReadOnlyDictionary<string, DocumentComment>? comments = null)
    {
        var body = new StringBuilder();
        MarkdownLine? previous = null;
        foreach (var line in MarkdownLines(comments))
        {
            body.Append(previous is { } last ? last.SeparatorBefore(line) : "").Append(line.Text);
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
            AppendRuns(line, paragraph.HeadingLevel > 0 ? WithoutBold(paragraph.Runs) : paragraph.Runs, comments, notes);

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
            AppendRuns(text, runs, comments, notes);
            return text.Replace('\n', ' ').ToString().Trim().Replace("|", "\\|", StringComparison.Ordinal);
        }
    }

    private static List<IReadOnlyList<RtfRun>> Cells(RtfParagraph row)
    {
        var cells = new List<IReadOnlyList<RtfRun>>();
        var cell = new List<RtfRun>();
        foreach (var (text, style) in row.Runs)
        {
            var parts = text.Split('\t');
            for (var i = 0; i < parts.Length; i++)
            {
                if (i > 0)
                {
                    // A tab closes a cell; what follows the last tab belongs to no cell.
                    cells.Add(cell);
                    cell = [];
                }

                if (parts[i].Length == 0)
                {
                    continue;
                }

                if (cell.Count > 0 && cell[^1].Style == style)
                {
                    cell[^1] = cell[^1] with { Text = cell[^1].Text + parts[i] };
                }
                else
                {
                    cell.Add(new RtfRun(parts[i], style));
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

        if (Paragraphs[start] is { ListMarker: null, IsQuote: false, HeadingLevel: 0 } && CodeFence.Parse(Paragraphs[start].Text) is { Marker: var fence })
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

    /// <summary>Strikethrough or a highlight over several runs, e.g. a link and the text after it, gets one pair of marks.</summary>
    private static void AppendRuns(
        StringBuilder line, IEnumerable<RtfRun> runs, IReadOnlyDictionary<string, DocumentComment>? comments, List<string> notes)
    {
        List<RtfRun> all = [.. runs];
        var next = 0;
        while (next < all.Count)
        {
            var (strikethrough, highlight) = (all[next].Style.Strikethrough, all[next].Style.Highlight);
            var count = strikethrough || highlight
                ? all.Skip(next).TakeWhile(r => r.Style.Strikethrough == strikethrough && r.Style.Highlight == highlight).Count()
                : 1;
            if (count == 1)
            {
                AppendRun(line, all[next++], comments, notes);
                continue;
            }

            var inner = new StringBuilder();
            foreach (var run in all.GetRange(next, count))
            {
                AppendRun(inner, run with { Style = run.Style with { Strikethrough = false, Highlight = false } }, comments, notes);
            }

            next += count;
            var text = inner.ToString();
            var core = text.Trim();
            var mark = core.Length == 0 ? "" : (strikethrough ? Mark(core, '~') : "") + (highlight ? Mark(core, '=') : "");
            line.Append(core.Length == 0 ? text : text.Replace(core, mark + core + string.Concat(mark.Reverse()), StringComparison.Ordinal));
        }
    }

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
        var mark = (style.Bold ? "**" : "") + (style.Italic ? "*" : "")
            + (style.Strikethrough ? Mark(core, '~') : "") + (style.Highlight ? Mark(core, '=') : "");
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

    /// <summary>A pair of characters around the text; empty when the same characters in the text would make the pair ambiguous.</summary>
    private static string Mark(string text, char mark)
    {
        var pair = new string(mark, 2);
        return text[0] == mark || text[^1] == mark || text.Contains(pair, StringComparison.Ordinal) ? "" : pair;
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
}