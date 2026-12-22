using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace Scrivener.Core.Rtf;

public readonly record struct RtfStyle(bool Bold, bool Italic, string? Link, bool Annotation);

public sealed record RtfRun(string Text, RtfStyle Style);

public sealed record RtfParagraph(IReadOnlyList<RtfRun> Runs)
{
    public string Text => string.Concat(Runs.Select(r => r.Text)).TrimEnd();
}

/// <summary>Komentarz lub przypis z <c>content.comments</c>.</summary>
public sealed record DocumentComment(string Id, bool IsFootnote, string Text);

/// <summary>Treść dokumentu RTF Scrivenera jako akapity z formatowaniem.</summary>
public sealed partial class RtfDocument
{
    private const string CommentScheme = "scrivcmt://";

    public static RtfDocument Empty { get; } = new([]);

    private RtfDocument(IReadOnlyList<RtfParagraph> paragraphs) => Paragraphs = paragraphs;

    public IReadOnlyList<RtfParagraph> Paragraphs { get; }

    /// <summary>Czysty tekst: jeden akapit w wierszu, z adnotacjami, bez komentarzy i przypisów.</summary>
    public string PlainText => string.Join('\n', Paragraphs.Select(p => p.Text)).TrimEnd();

    public static RtfDocument Parse(ReadOnlySpan<byte> rtf) => new(ResolveMarkers(RtfReader.Read(rtf)));

    public string ToMarkdown(IReadOnlyDictionary<string, DocumentComment>? comments = null)
    {
        var body = new StringBuilder();
        var notes = new List<string>();
        foreach (var paragraph in Paragraphs)
        {
            var line = new StringBuilder();
            foreach (var run in paragraph.Runs)
            {
                AppendRun(line, run, comments, notes);
            }

            // Tabulator na początku akapitu byłby w Markdown blokiem kodu.
            var text = line.ToString().Trim();
            if (text.Length > 0)
            {
                body.Append(body.Length > 0 ? "\n\n" : "").Append(text);
            }
        }

        for (var i = 0; i < notes.Count; i++)
        {
            body.Append(i == 0 ? "\n\n" : "\n").Append(CultureInfo.InvariantCulture, $"[^{i + 1}]: {notes[i]}");
        }

        return body.ToString();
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
    /// więc szukamy go w złożonym tekście akapitu. Adnotacja może obejmować kilka akapitów.
    /// </summary>
    private static List<RtfParagraph> ResolveMarkers(IReadOnlyList<RtfParagraph> source)
    {
        var result = new List<RtfParagraph>(source.Count);
        var inAnnotation = false;
        foreach (var paragraph in source)
        {
            var text = string.Concat(paragraph.Runs.Select(r => r.Text));
            var styles = paragraph.Runs.SelectMany(r => Enumerable.Repeat(r.Style, r.Text.Length)).ToArray();
            var runs = new RunBuilder();
            var position = 0;
            foreach (Match marker in Markers().Matches(text))
            {
                Copy(position, marker.Index);
                position = marker.Index + marker.Length;
                inAnnotation = marker.Groups["start"].Success || (!marker.Groups["end"].Success && inAnnotation);
            }

            Copy(position, text.Length);
            result.Add(new RtfParagraph(runs.Build()));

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

    // Znaczniki stylów <$Scr_H::1> są znane tylko ze styles.xml; usuwamy je, nie interpretując.
    [GeneratedRegex(@"(?<start>\{\\Scrv_annot(?:\s*\\color=\{[^}]*\})?\s*\\text=)|(?<end>\s?\\end_Scrv_annot\})|<!?\$Scr_\w+::\d+>")]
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
