using System.Text;
using System.Text.RegularExpressions;
using Scrivener.Core.Model;
using Scrivener.Core.Rtf;

namespace Scrivener.Core.Text;

/// <summary>
/// The difference between the text in the file and what the document shows, e.g. a wiki link shown as an internal link.
/// </summary>
public interface IMarkdownView
{
    /// <summary>Markdown to show. Keeps the number and order of lines; applying it a second time changes nothing.</summary>
    string Show(string markdown);

    /// <summary>The form in which a changed paragraph is written to the file.</summary>
    /// <param name="shown">Paragraph from the document.</param>
    /// <param name="original">The paragraph as it was in the file before the change; <c>null</c> for a new paragraph.</param>
    string Restore(string shown, string? original);
}

/// <summary>
/// Transfers document content to existing Markdown. Paragraphs that did not change in the document stay in the file character
/// for character, with the spacing between them: Scrivener does not store e.g. the kind of bullet or line breaks.
/// </summary>
public static partial class MarkdownMerge
{
    /// <summary>Source paragraph: its form after a pass through Scrivener and its place in the file.</summary>
    private sealed record Source(string Rendered, int Start, int End, MarkdownLineKind Kind);

    public static string Apply(
        string markdown, RtfDocument document, IReadOnlyDictionary<string, DocumentComment> comments, StyleSheet styles,
        IMarkdownView? view = null)
    {
        var target = document.MarkdownLines(comments);
        var shown = Shown(target, view, styles);
        var source = Paragraphs(markdown, view, styles);
        var newLine = markdown.Contains("\r\n", StringComparison.Ordinal) ? "\r\n" : "\n";
        var pieces = TextDiff.Compare([.. source.Select(s => PolishMarkers.ToEnglish(s.Rendered))], [.. shown.Select(PolishMarkers.ToEnglish)]);

        var output = new StringBuilder(source.Count > 0 ? markdown[..source[0].Start] : "");
        MarkdownLine? previous = null;
        var previousSource = -1;
        var previousChanged = false;
        int from = 0, to = 0, index = 0;
        while (index < pieces.Count)
        {
            if (pieces[index].Kind == DiffKind.Same)
            {
                Emit(target[to++], from, markdown[source[from].Start..source[from].End], isChanged: false);
                from++;
                index++;
                continue;
            }

            var block = pieces.Skip(index).TakeWhile(p => p.Kind != DiffKind.Same).ToList();
            var removed = block.Count(p => p.Kind == DiffKind.Removed);
            var added = block.Count - removed;
            for (var i = 0; i < added; i++)
            {
                // A changed paragraph takes the place of the old one and inherits its spacing, indentation and bullet.
                var line = target[to++];
                var old = i < removed ? source[from + i] : null;
                Emit(line, old is null ? -1 : from + i, Changed(line, old).Replace("\n", newLine, StringComparison.Ordinal), isChanged: true);
            }

            from += removed;
            index += block.Count;
        }

        if (previous is null)
        {
            return "";
        }

        return previousSource == source.Count - 1 && previousSource >= 0
            ? output.Append(markdown, source[^1].End, markdown.Length - source[^1].End).ToString()
            : output.Append(newLine).ToString();

        void Emit(MarkdownLine line, int sourceIndex, string text, bool isChanged)
        {
            if (previous is { } last)
            {
                // Changed lines that start with a pipe must not form a table by accident.
                var mayFormTable = last.Kind == MarkdownLineKind.Paragraph && line.Kind == MarkdownLineKind.Paragraph
                    && (isChanged || previousChanged) && last.Text.StartsWith('|') && text.StartsWith('|');
                output.Append(sourceIndex > 0 && previousSource == sourceIndex - 1 && !mayFormTable
                    ? markdown[source[previousSource].End..source[sourceIndex].Start]
                    : MarkdownLine.Separator(last, line).Replace("\n", newLine, StringComparison.Ordinal));
            }

            output.Append(text);
            previous = line;
            previousSource = sourceIndex;
            previousChanged = isChanged;
        }

        string Changed(MarkdownLine line, Source? old)
        {
            var original = old is null ? null : markdown[old.Start..old.End];
            if (line.Kind == MarkdownLineKind.Code)
            {
                return old?.Kind == MarkdownLineKind.Code ? WithFence(original!, line.Text) : line.Text;
            }

            if (line.Kind == MarkdownLineKind.Table)
            {
                return Table(line.Text, old?.Kind == MarkdownLineKind.Table ? original : null, old?.Rendered);
            }

            var text = view?.Restore(line.Text, old?.Kind is MarkdownLineKind.Code or MarkdownLineKind.Table ? null : original) ?? line.Text;
            return old is null ? text : WithMarker(old, text);
        }

        // Unchanged table rows and the column alignment stay as they are in the file.
        string Table(string text, string? original, string? rendered)
        {
            var rows = text.Split('\n');
            var keys = Normalized(view?.Show(text) ?? text, styles).Split('\n');
            var old = original?.ReplaceLineEndings("\n").Split('\n') ?? [];
            var oldKeys = rendered?.Split('\n') ?? [];
            for (var i = 0; i < rows.Length; i++)
            {
                var same = old.Length == oldKeys.Length ? Array.IndexOf(oldKeys, keys[i]) : -1;
                rows[i] = same >= 0 ? old[same] : view?.Restore(rows[i], old.Length == rows.Length ? old[i] : original) ?? rows[i];
            }

            return string.Join('\n', rows);
        }

        string WithMarker(Source old, string text)
        {
            var (before, after) = (ListMarker().Match(old.Rendered), ListMarker().Match(text));
            return after.Success && before.Value == after.Value
                ? ListMarker().Match(markdown[old.Start..old.End]).Value + text[after.Length..]
                : text;
        }
    }

    /// <summary>Fence of the code block that starts in this line; <c>null</c> when none starts.</summary>
    public static string? FenceOf(string line) => MarkdownParser.FenceOf(line);

    /// <summary>Number of rows of the table that starts in line <paramref name="start"/>; 0 when it is not a table.</summary>
    public static int TableLength(IReadOnlyList<string> lines, int start) =>
        MarkdownParser.TableLength(i => start + i < lines.Count ? lines[start + i] : null);

    /// <summary>Code block with the language and fence from the file, unless the new code would close it.</summary>
    private static string WithFence(string original, string text)
    {
        var old = original.ReplaceLineEndings("\n").Split('\n');
        var lines = text.Split('\n');
        return MarkdownParser.FenceOf(old[0]) is { } fence && !lines[1..^1].Any(l => l.Trim() == fence)
            ? string.Join('\n', [old[0], .. lines[1..^1], fence])
            : text;
    }

    /// <summary>Form for comparison: a document with the literal form and one with the shown form mean the same.</summary>
    private static string[] Shown(List<MarkdownLine> lines, IMarkdownView? view, StyleSheet styles)
    {
        // A comment or code may span several paragraphs, so the view gets the whole text.
        var joined = string.Join('\n', lines.Select(l => l.Text));
        var all = (view?.Show(joined) ?? joined).Split('\n');
        var result = new List<string>();
        var position = 0;
        foreach (var line in lines)
        {
            var count = line.Text.AsSpan().Count('\n') + 1;
            var text = string.Join('\n', all.Skip(position).Take(count));
            result.Add(line.Kind == MarkdownLineKind.Code ? WithoutLanguage(text) : text == line.Text && line.Kind != MarkdownLineKind.Table ? text : Normalized(text, styles));
            position += count;
        }

        return [.. result];
    }

    /// <summary>The view may have combined bold differently than the server will read it. List indentation only makes sense in the whole document.</summary>
    private static string Normalized(string text, StyleSheet styles)
    {
        var marker = ListMarker().Match(text).Value;
        return marker + Render(text[marker.Length..], styles).ToMarkdown();
    }

    private static string WithoutLanguage(string code)
    {
        var lines = code.Split('\n');
        return $"```\n{string.Join('\n', lines[1..^1]).Trim('\n')}\n```";
    }

    /// <summary>The content a document will have after <paramref name="markdown"/> is written to it.</summary>
    public static RtfDocument Render(string markdown, StyleSheet styles)
    {
        var (rtf, used) = RtfWriter.FromMarkdown(markdown, null, styles, _ => RtfImage.Placeholder);
        var ids = used is null ? [] : StyleSheet.ParseIds(used);
        return RtfDocument.Parse(rtf, styles.Resolver(ids));
    }

    /// <summary>Non-empty source paragraphs. What lies between them (empty lines, a lone <c>&gt;</c>) is spacing.</summary>
    private static List<Source> Paragraphs(string markdown, IMarkdownView? view, StyleSheet styles)
    {
        var visible = view?.Show(markdown.ReplaceLineEndings("\n")) ?? markdown;
        var blocks = MarkdownParser.Parse(visible, styles);
        var lines = LineRanges(markdown);
        var result = new List<Source>();
        var rendered = Render(visible, styles).MarkdownLines();
        var keys = Shown(rendered, view, styles);
        for (var i = 0; i < rendered.Count; i++)
        {
            // Empty lines at the end of code are not document paragraphs, but they belong to the block.
            var last = rendered[i].Last;
            while (blocks[last].Kind == BlockKind.Code && last + 1 < blocks.Count && blocks[last + 1].Kind == BlockKind.Code)
            {
                last++;
            }

            result.Add(new Source(
                keys[i], lines[blocks[rendered[i].Index].FirstLine].Start, lines[blocks[last].LastLine].End, rendered[i].Kind));
        }

        return result;
    }

    private static List<(int Start, int End)> LineRanges(string text)
    {
        var result = new List<(int, int)>();
        var start = 0;
        foreach (Match match in LineEnd().Matches(text))
        {
            result.Add((start, match.Index));
            start = match.Index + match.Length;
        }

        result.Add((start, text.Length));
        return result;
    }

    /// <summary>The same line endings that <see cref="string.ReplaceLineEndings()"/> recognizes.</summary>
    [GeneratedRegex(@"\r\n|[\r\n\f\u0085\u2028\u2029]")]
    private static partial Regex LineEnd();

    [GeneratedRegex(@"\A[ \t]*(?:[-*+]|[0-9]+[.)])[ \t]+")]
    private static partial Regex ListMarker();
}
