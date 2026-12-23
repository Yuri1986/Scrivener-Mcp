using System.Text;
using System.Text.RegularExpressions;
using Scrivener.Core.Model;
using Scrivener.Core.Rtf;

namespace Scrivener.Core.Text;

/// <summary>
/// Przenosi treść dokumentu do istniejącego Markdown. Akapity, które w dokumencie się nie zmieniły, zostają w pliku
/// znak w znak, razem z odstępami między nimi: Scrivener nie przechowuje np. rodzaju punktora ani podziału na wiersze.
/// </summary>
public static partial class MarkdownMerge
{
    /// <summary>Akapit źródła: jego postać po przejściu przez Scrivenera i miejsce w pliku.</summary>
    private sealed record Source(string Rendered, int Start, int End);

    public static string Apply(
        string markdown, RtfDocument document, IReadOnlyDictionary<string, DocumentComment> comments, StyleSheet styles)
    {
        var target = document.MarkdownLines(comments);
        var source = Paragraphs(markdown, styles);
        var newLine = markdown.Contains("\r\n", StringComparison.Ordinal) ? "\r\n" : "\n";
        var pieces = TextDiff.Compare([.. source.Select(s => s.Rendered)], [.. target.Select(t => t.Text)]);

        var output = new StringBuilder(source.Count > 0 ? markdown[..source[0].Start] : "");
        MarkdownLine? previous = null;
        var previousSource = -1;
        int from = 0, to = 0, index = 0;
        while (index < pieces.Count)
        {
            if (pieces[index].Kind == DiffKind.Same)
            {
                Emit(target[to++], from, markdown[source[from].Start..source[from].End]);
                from++;
                index++;
                continue;
            }

            var block = pieces.Skip(index).TakeWhile(p => p.Kind != DiffKind.Same).ToList();
            var removed = block.Count(p => p.Kind == DiffKind.Removed);
            var added = block.Count - removed;
            for (var i = 0; i < added; i++)
            {
                // Zmieniony akapit zajmuje miejsce starego i przejmuje jego odstępy, wcięcie i punktor.
                var line = target[to++];
                Emit(line, i < removed ? from + i : -1, i < removed ? WithMarker(source[from + i], line.Text) : line.Text);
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

        void Emit(MarkdownLine line, int sourceIndex, string text)
        {
            if (previous is { } last)
            {
                output.Append(sourceIndex > 0 && previousSource == sourceIndex - 1
                    ? markdown[source[previousSource].End..source[sourceIndex].Start]
                    : MarkdownLine.Separator(last, line).Replace("\n", newLine, StringComparison.Ordinal));
            }

            output.Append(text);
            previous = line;
            previousSource = sourceIndex;
        }

        string WithMarker(Source old, string text)
        {
            var (before, after) = (ListMarker().Match(old.Rendered), ListMarker().Match(text));
            return after.Success && before.Value == after.Value
                ? ListMarker().Match(markdown[old.Start..old.End]).Value + text[after.Length..]
                : text;
        }
    }

    /// <summary>Treść, jaką dokument będzie miał po zapisaniu w nim <paramref name="markdown"/>.</summary>
    internal static RtfDocument Render(string markdown, StyleSheet styles)
    {
        var (rtf, used) = RtfWriter.FromMarkdown(markdown, null, styles);
        var ids = used is null ? [] : StyleSheet.ParseIds(used);
        return RtfDocument.Parse(rtf, n => n < ids.Length && styles.IsBlockQuote(ids[n]));
    }

    /// <summary>Niepuste akapity źródła. To, co między nimi (puste wiersze, sam znak <c>&gt;</c>), jest odstępem.</summary>
    private static List<Source> Paragraphs(string markdown, StyleSheet styles)
    {
        var blocks = MarkdownParser.Parse(markdown);
        var lines = LineRanges(markdown);
        var result = new List<Source>();
        foreach (var line in Render(markdown, styles).MarkdownLines())
        {
            var block = blocks[line.Index];
            result.Add(new Source(line.Text, lines[block.FirstLine].Start, lines[block.LastLine].End));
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

    /// <summary>Te same końce wierszy, które rozpoznaje <see cref="string.ReplaceLineEndings()"/>.</summary>
    [GeneratedRegex(@"\r\n|[\r\n\f\u0085\u2028\u2029]")]
    private static partial Regex LineEnd();

    [GeneratedRegex(@"\A[ \t]*(?:[-*+]|[0-9]+[.)])[ \t]+")]
    private static partial Regex ListMarker();
}
