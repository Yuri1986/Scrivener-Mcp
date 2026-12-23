using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace Scrivener.Core.Rtf;

public readonly record struct RtfStyle(bool Bold, bool Italic, string? Link, bool Annotation);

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
}

/// <summary>Komentarz lub przypis z <c>content.comments</c>.</summary>
public sealed record DocumentComment(string Id, bool IsFootnote, string Text);

internal enum MarkdownLineKind
{
    Paragraph,
    ListItem,
    Quote,
    Note,
}

/// <summary>Akapit zapisany w Markdown. <c>Index</c> to jego numer w <see cref="RtfDocument.Paragraphs"/>; -1 dla przypisu.</summary>
internal readonly record struct MarkdownLine(string Text, MarkdownLineKind Kind, int Index)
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
    private const string CommentScheme = "scrivcmt://";

    public static RtfDocument Empty { get; } = new([]);

    private RtfDocument(IReadOnlyList<RtfParagraph> paragraphs) => Paragraphs = paragraphs;

    public IReadOnlyList<RtfParagraph> Paragraphs { get; }

    /// <summary>Czysty tekst: jeden akapit w wierszu, z adnotacjami, bez komentarzy, przypisów i znaków list.</summary>
    public string PlainText => string.Join('\n', Paragraphs.Select(p => p.Text)).TrimEnd();

    /// <param name="rtf">Treść pliku.</param>
    /// <param name="isQuoteStyle">Czy styl o tym numerze z <c>content.styles</c> to cytat blokowy.</param>
    public static RtfDocument Parse(ReadOnlySpan<byte> rtf, Func<int, bool>? isQuoteStyle = null) =>
        new(ResolveMarkers(RtfReader.Read(rtf), isQuoteStyle ?? (_ => false)));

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
            var paragraph = Paragraphs[i];
            var line = new StringBuilder();
            // Pogrubienie całego nagłówka pochodzi z jego stylu.
            var plainHeading = paragraph.HeadingLevel > 0 && paragraph.Runs.All(r => r.Style.Bold || string.IsNullOrWhiteSpace(r.Text));
            foreach (var run in plainHeading ? paragraph.Runs.Select(r => r with { Style = r.Style with { Bold = false } }) : paragraph.Runs)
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
                lines.Add(new MarkdownLine(Prefix(paragraph) + text, kind, i));
            }
        }

        lines.AddRange(notes.Select((note, i) => new MarkdownLine($"[^{i + 1}]: {note}", MarkdownLineKind.Note, -1)));
        return lines;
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
        var formatted = mark + core.Replace("*", "\\*", StringComparison.Ordinal) + new string([.. mark.Reverse()]);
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

        line.Append(text, 0, start).Append(formatted).Append(text, start + core.Length, text.Length - start - core.Length);
    }

    /// <summary>
    /// Zamienia tekstowe znaczniki Scrivenera na styl. Znacznik bywa podzielony między grupy RTF,
    /// więc szukamy go w złożonym tekście akapitu. Adnotacja i styl mogą obejmować kilka akapitów.
    /// </summary>
    private static List<RtfParagraph> ResolveMarkers(IReadOnlyList<RtfParagraph> source, Func<int, bool> isQuoteStyle)
    {
        var result = new List<RtfParagraph>(source.Count);
        var inAnnotation = false;
        var openHeading = 0;
        var openQuote = false;
        foreach (var paragraph in source)
        {
            var text = string.Concat(paragraph.Runs.Select(r => r.Text));
            var styles = paragraph.Runs.SelectMany(r => Enumerable.Repeat(r.Style, r.Text.Length)).ToArray();
            var runs = new RunBuilder();
            var position = 0;
            var heading = openHeading;
            var quote = openQuote;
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
                        heading = Math.Max(heading, openHeading);
                    }
                    else if (marker.Groups["style"].Value == "Ps")
                    {
                        openQuote = !closes && isQuoteStyle(number);
                        quote |= openQuote;
                    }
                }
                else
                {
                    inAnnotation = marker.Groups["start"].Success;
                }
            }

            Copy(position, text.Length);
            result.Add(paragraph with { Runs = runs.Build(), HeadingLevel = heading, IsQuote = quote });

            void Copy(int from, int to)
            {
                for (var i = from; i < to; i++)
                {
                    runs.Append(text[i], styles[i] with { Annotation = inAnnotation });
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
