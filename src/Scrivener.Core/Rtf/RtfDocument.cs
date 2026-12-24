using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using Scrivener.Core.Text;

namespace Scrivener.Core.Rtf;

public readonly record struct RtfStyle(bool Bold, bool Italic, string? Link, bool Annotation)
{
    /// <summary>Tekst w stylu „Code Span”.</summary>
    public bool Code { get; init; }

    /// <summary>Klucz obrazu do zapisania; w odczytanym dokumencie zawsze <c>null</c>.</summary>
    public string? Image { get; init; }
}

public sealed record RtfRun(string Text, RtfStyle Style);

public sealed record RtfParagraph(IReadOnlyList<RtfRun> Runs)
{
    public string Text => string.Concat(Runs.Select(r => r.Text)).TrimEnd();

    /// <summary>Znak punktora albo numer wyświetlany przed elementem listy; <c>null</c> poza listą.</summary>
    public string? ListMarker { get; init; }

    public int ListLevel { get; init; }

    /// <summary>Poziom nagłówka ze stylu Scrivenera, od 1; 0 = zwykły akapit.</summary>
    public int HeadingLevel { get; init; }

    public bool IsQuote { get; init; }

    /// <summary>Akapit w stylu „Code Block”.</summary>
    public bool IsCode { get; init; }

    /// <summary>Wiersz tabeli. Każdą komórkę kończy tabulator.</summary>
    public bool IsRow { get; init; }

    public bool IsLastRow { get; init; }
}

/// <summary>Komentarz lub przypis z <c>content.comments</c>.</summary>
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
/// Akapit, cały blok kodu albo cała tabela w Markdown. <c>Index</c> i <c>Last</c> to numery pierwszego i ostatniego akapitu
/// w <see cref="RtfDocument.Paragraphs"/>; -1 dla przypisu.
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

/// <summary>Treść dokumentu RTF Scrivenera jako akapity z formatowaniem.</summary>
public sealed partial class RtfDocument
{
    /// <summary>Miejsce obrazu w tekście akapitu.</summary>
    internal const char ImageCharacter = '\uFFFC';

    /// <summary>Obraz w Markdown odczytanym z dokumentu. Dokument nie przechowuje nazwy pliku.</summary>
    public const string ImageText = "![obraz]";

    private const string CommentScheme = "scrivcmt://";

    public static RtfDocument Empty { get; } = new([]);

    private RtfDocument(IReadOnlyList<RtfParagraph> paragraphs) => Paragraphs = paragraphs;

    public IReadOnlyList<RtfParagraph> Paragraphs { get; }

    /// <summary>Czysty tekst: jeden akapit w wierszu, z adnotacjami, bez komentarzy, przypisów i znaków list.</summary>
    public string PlainText => string.Join('\n', Paragraphs.Select(p => p.Text.Replace(ImageCharacter.ToString(), "", StringComparison.Ordinal).TrimEnd())).TrimEnd();

    public int ImageCount => Paragraphs.Sum(p => p.Text.Count(c => c == ImageCharacter));

    /// <param name="rtf">Treść pliku.</param>
    /// <param name="styleOf">Znaczenie stylu o tym numerze z <c>content.styles</c>.</param>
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

    /// <summary>Niepuste akapity w Markdown, a po nich przypisy i komentarze.</summary>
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
            // Pogrubienie całego nagłówka pochodzi z jego stylu.
            foreach (var run in paragraph.HeadingLevel > 0 ? WithoutBold(paragraph.Runs) : paragraph.Runs)
            {
                AppendRun(line, run, comments, notes);
            }

            // Tabulator na początku akapitu byłby w Markdown blokiem kodu.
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

    /// <summary>Koniec tabeli, która zaczyna się w akapicie <paramref name="start"/>.</summary>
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
        // Pierwszy wiersz to nagłówek, więc jego pogrubienie nie jest wyróżnieniem.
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

    /// <summary>Bez pogrubienia, jeśli obejmuje całość: pochodzi wtedy z roli tekstu, a nie od autora.</summary>
    private static IEnumerable<RtfRun> WithoutBold(IReadOnlyList<RtfRun> runs) =>
        runs.All(r => r.Style.Bold || r.Text.All(c => c == ImageCharacter || char.IsWhiteSpace(c))) ? runs.Select(r => r with { Style = r.Style with { Bold = false } }) : runs;

    /// <summary>Koniec bloku kodu, który zaczyna się w akapicie <paramref name="start"/>: w stylu „Code Block” albo z ogrodzeniem w tekście.</summary>
    private int CodeEnd(int start)
    {
        if (Paragraphs[start].IsCode)
        {
            var end = start + 1;
            // Pusty akapit mógł stracić styl, a nie rozdziela kodu.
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
            formatted = $"[Adnotacja: {formatted}]";
        }

        if (style.Link?.StartsWith(CommentScheme, StringComparison.Ordinal) == true)
        {
            if (comments?.GetValueOrDefault(style.Link[CommentScheme.Length..]) is { } comment)
            {
                notes.Add((comment.IsFootnote ? "Przypis: " : "Komentarz: ") + comment.Text.ReplaceLineEndings(" "));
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
    /// Zamienia tekstowe znaczniki Scrivenera na styl. Znacznik bywa podzielony między grupy RTF,
    /// więc szukamy go w złożonym tekście akapitu. Adnotacja i styl mogą obejmować kilka akapitów, a Scrivener otwiera styl
    /// często już na końcu poprzedniego akapitu, więc liczy się styl tekstu, a nie położenie znacznika.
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
                        // Pusty wiersz kodu ma tylko znaczniki.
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

    // Scr_H to poziom nagłówka, a Scr_Ps numer stylu z content.styles (docs/FORMAT.md, 3.2). Pozostałe style są pomijane.
    [GeneratedRegex(@"(?<start>\{\\Scrv_annot(?:\s*\\color=\{[^}]*\})?\s*\\text=)|(?<end>\s?\\end_Scrv_annot\})|<!?\$Scr_(?<style>\w+)::(?<number>\d{1,9})>")]
    private static partial Regex Markers();
}

/// <summary>Skleja kolejne znaki o tym samym stylu.</summary>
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
