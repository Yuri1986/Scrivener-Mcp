using System.Text;
using System.Text.RegularExpressions;
using Scrivener.Core.Model;
using Scrivener.Core.Rtf;

namespace Scrivener.Core.Text;

/// <summary>
/// Różnica między zapisem w pliku a tym, co widać w dokumencie, np. link wiki pokazany jako link wewnętrzny.
/// </summary>
public interface IMarkdownView
{
    /// <summary>Markdown do pokazania. Zachowuje liczbę i kolejność wierszy; zastosowany drugi raz niczego nie zmienia.</summary>
    string Show(string markdown);

    /// <summary>Zapis zmienionego akapitu do pliku.</summary>
    /// <param name="shown">Akapit z dokumentu.</param>
    /// <param name="original">Zapis akapitu w pliku przed zmianą; <c>null</c> dla nowego akapitu.</param>
    string Restore(string shown, string? original);
}

/// <summary>
/// Przenosi treść dokumentu do istniejącego Markdown. Akapity, które w dokumencie się nie zmieniły, zostają w pliku
/// znak w znak, razem z odstępami między nimi: Scrivener nie przechowuje np. rodzaju punktora ani podziału na wiersze.
/// </summary>
public static partial class MarkdownMerge
{
    /// <summary>Akapit źródła: jego postać po przejściu przez Scrivenera i miejsce w pliku.</summary>
    private sealed record Source(string Rendered, int Start, int End, bool IsCode);

    public static string Apply(
        string markdown, RtfDocument document, IReadOnlyDictionary<string, DocumentComment> comments, StyleSheet styles,
        IMarkdownView? view = null)
    {
        var target = document.MarkdownLines(comments);
        var shown = Shown(target, view, styles);
        var source = Paragraphs(markdown, view, styles);
        var newLine = markdown.Contains("\r\n", StringComparison.Ordinal) ? "\r\n" : "\n";
        var pieces = TextDiff.Compare([.. source.Select(s => s.Rendered)], shown);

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
                var old = i < removed ? source[from + i] : null;
                Emit(line, old is null ? -1 : from + i, Changed(line, old).Replace("\n", newLine, StringComparison.Ordinal));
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

        string Changed(MarkdownLine line, Source? old)
        {
            var original = old is null ? null : markdown[old.Start..old.End];
            if (line.Kind == MarkdownLineKind.Code)
            {
                return old is { IsCode: true } ? WithFence(original!, line.Text) : line.Text;
            }

            var text = view?.Restore(line.Text, old is { IsCode: false } ? original : null) ?? line.Text;
            return old is null ? text : WithMarker(old, text);
        }

        string WithMarker(Source old, string text)
        {
            var (before, after) = (ListMarker().Match(old.Rendered), ListMarker().Match(text));
            return after.Success && before.Value == after.Value
                ? ListMarker().Match(markdown[old.Start..old.End]).Value + text[after.Length..]
                : text;
        }
    }

    /// <summary>Ogrodzenie bloku kodu, który zaczyna się w tym wierszu; <c>null</c>, gdy się nie zaczyna.</summary>
    public static string? FenceOf(string line) => MarkdownParser.FenceOf(line);

    /// <summary>Blok kodu z językiem i ogrodzeniem z pliku, o ile nowy kod go nie zamyka.</summary>
    private static string WithFence(string original, string text)
    {
        var old = original.ReplaceLineEndings("\n").Split('\n');
        var lines = text.Split('\n');
        return MarkdownParser.FenceOf(old[0]) is { } fence && !lines[1..^1].Any(l => l.Trim() == fence)
            ? string.Join('\n', [old[0], .. lines[1..^1], fence])
            : text;
    }

    /// <summary>Postać do porównania: dokument z literalnym zapisem i z pokazanym znaczą to samo.</summary>
    private static string[] Shown(List<MarkdownLine> lines, IMarkdownView? view, StyleSheet styles)
    {
        // Komentarz albo kod może obejmować kilka akapitów, więc widok dostaje cały tekst.
        var joined = string.Join('\n', lines.Select(l => l.Text));
        var all = (view?.Show(joined) ?? joined).Split('\n');
        var result = new List<string>();
        var position = 0;
        foreach (var line in lines)
        {
            var count = line.Text.AsSpan().Count('\n') + 1;
            var text = string.Join('\n', all.Skip(position).Take(count));
            result.Add(line.Kind == MarkdownLineKind.Code ? WithoutLanguage(text) : text == line.Text ? text : Normalized(text));
            position += count;
        }

        return [.. result];

        // Widok mógł złożyć pogrubienia inaczej, niż odczyta je serwer. Wcięcie listy ma sens tylko w całym dokumencie.
        string Normalized(string text)
        {
            var marker = ListMarker().Match(text).Value;
            return marker + Render(text[marker.Length..], styles).ToMarkdown();
        }
    }

    private static string WithoutLanguage(string code)
    {
        var lines = code.Split('\n');
        return $"```\n{string.Join('\n', lines[1..^1]).Trim('\n')}\n```";
    }

    /// <summary>Treść, jaką dokument będzie miał po zapisaniu w nim <paramref name="markdown"/>.</summary>
    public static RtfDocument Render(string markdown, StyleSheet styles)
    {
        var (rtf, used) = RtfWriter.FromMarkdown(markdown, null, styles);
        var ids = used is null ? [] : StyleSheet.ParseIds(used);
        return RtfDocument.Parse(rtf, styles.Resolver(ids));
    }

    /// <summary>Niepuste akapity źródła. To, co między nimi (puste wiersze, sam znak <c>&gt;</c>), jest odstępem.</summary>
    private static List<Source> Paragraphs(string markdown, IMarkdownView? view, StyleSheet styles)
    {
        var visible = view?.Show(markdown.ReplaceLineEndings("\n")) ?? markdown;
        var blocks = MarkdownParser.Parse(visible, styles.CodeBlock is not null);
        var lines = LineRanges(markdown);
        var result = new List<Source>();
        var rendered = Render(visible, styles).MarkdownLines();
        var keys = Shown(rendered, view, styles);
        for (var i = 0; i < rendered.Count; i++)
        {
            // Blok kodu to kilka akapitów, także pustych na końcu.
            var isCode = rendered[i].Kind == MarkdownLineKind.Code;
            var last = !isCode ? rendered[i].Index : i + 1 < rendered.Count ? rendered[i + 1].Index - 1 : blocks.Count - 1;

            result.Add(new Source(
                keys[i], lines[blocks[rendered[i].Index].FirstLine].Start, lines[blocks[last].LastLine].End, isCode));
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
