using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using Scrivener.Core.Text;

namespace Scrivener.Core.Rtf;

/// <summary>Tworzy RTF w układzie Scrivenera (docs/FORMAT.md, 3.2) i dopisuje do istniejącego, zachowując jego treść bajt w bajt.</summary>
internal static partial class RtfWriter
{
    private const string DefaultHeader =
        "{\\rtf1\\ansi\\ansicpg1252\\uc1\\deff0\n{\\fonttbl{\\f0\\fnil\\fcharset238\\fprq2 Calibri;}}\n" +
        "{\\colortbl;\\red0\\green0\\blue0;\\red255\\green255\\blue255;}\n\\paperw12240\\paperh15840\\margl1800\\margr1800\\margt1440\\margb1440\\f0\\fs24\\cf0\n";

    /// <summary>Akapit do dopisania.</summary>
    public readonly record struct Paragraph(string Text, bool Bold = false);

    /// <summary>
    /// Dopisuje akapity na końcu dokumentu. Gdy dokumentu nie ma, tworzy go z nagłówkiem (czcionki, kolory, strona)
    /// skopiowanym z <paramref name="template"/>.
    /// </summary>
    public static byte[] Append(byte[]? document, byte[]? template, IEnumerable<Paragraph> paragraphs)
    {
        // Latin1 zamienia bajty na znaki jeden do jednego, więc nie zmienia istniejącej treści.
        var existing = document is null ? null : Encoding.Latin1.GetString(document).TrimEnd();
        if (existing is not null && !existing.EndsWith('}'))
        {
            throw new InvalidDataException("RTF nie kończy się zamknięciem grupy.");
        }

        var header = Header(existing) ?? Header(template is null ? null : Encoding.Latin1.GetString(template)) ?? DefaultHeader;
        var size = FontSize().Match(header) is { Success: true } match ? match.Value : "";
        var text = new StringBuilder(existing is null ? header : existing[..^1]);
        var first = existing is null;
        foreach (var paragraph in paragraphs)
        {
            text.Append(first ? "" : "\n\\par").Append("\\pard\\plain \\ltrch\\loch {\\f0").Append(size)
                .Append(paragraph.Bold ? "\\b1" : "\\b0").Append("\\i0 ").Append(Escape(paragraph.Text)).Append('}');
            first = false;
        }

        return Encoding.Latin1.GetBytes(text.Append('}').ToString());
    }

    /// <summary>
    /// Zamienia Markdown na nowy dokument z nagłówkiem skopiowanym z <paramref name="template"/>.
    /// <c>Styles</c> to treść <c>content.styles</c> albo <c>null</c>, gdy dokument nie używa stylów.
    /// </summary>
    public static (byte[] Rtf, byte[]? Styles) FromMarkdown(string markdown, byte[]? template, StyleSheet sheet)
    {
        var blocks = MarkdownParser.Parse(markdown, sheet.CodeBlock is not null);
        var header = WithoutGroup(WithoutGroup(
            Header(template is null ? null : Encoding.Latin1.GetString(template)) ?? DefaultHeader, "{\\*\\listtable"), "{\\*\\listoverridetable");
        var size = FontSize().Match(header) is { Success: true } match ? int.Parse(match.ValueSpan[3..], CultureInfo.InvariantCulture) : 24;
        var tables = ListTables(blocks, size);
        var codeFont = 0;
        if (sheet.CodeBlock is { Font: { } font } && blocks.Any(b => b.Kind == BlockKind.Code))
        {
            (header, codeFont) = WithFont(header, font);
        }

        var page = header.IndexOf("\\paperw", StringComparison.Ordinal);
        var text = new StringBuilder(tables.Length == 0 ? header : page < 0 ? header + tables : header.Insert(page, tables));
        var used = new List<string>();
        MarkdownBlock? previous = null;
        foreach (var block in blocks)
        {
            text.Append(previous is null ? "" : "\n\\par");
            var style = block.Kind switch
            {
                BlockKind.Heading => sheet.Heading(block.Level),
                BlockKind.Quote => sheet.BlockQuote,
                BlockKind.Code => sheet.CodeBlock,
                _ => null,
            };
            if (block.Kind is BlockKind.Bullet or BlockKind.Number)
            {
                AppendListItem(text, block, continues: previous?.List == block.List, size);
            }
            else if (style is not null)
            {
                if (!used.Contains(style.Id))
                {
                    used.Add(style.Id);
                }

                var index = used.IndexOf(style.Id);
                var (open, close) = block.Kind == BlockKind.Heading
                    ? ($"<$Scr_Ps::{index}><$Scr_H::{block.Level}>", $"<!$Scr_H::{block.Level}><!$Scr_Ps::{index}>")
                    : ($"<$Scr_Ps::{index}>", $"<!$Scr_Ps::{index}>");
                text.Append("\\pard\\plain ").Append(style.ParagraphCodes).Append("\\ltrch\\loch ");
                AppendRuns(text, [new RtfRun(open, default), .. block.Runs, new RtfRun(close, default)], style.FontSize ?? size, style.Bold, style.Italic,
                    block.Kind == BlockKind.Code ? codeFont : 0);
            }
            else
            {
                // Bez stylu w projekcie nagłówek i cytat zostają zapisane dosłownie, ze swoimi znakami.
                var runs = block.Kind == BlockKind.Paragraph ? block.Runs : MarkdownParser.Inline(block.Source);
                text.Append("\\pard\\plain \\sa120\\ltrch\\loch ");
                AppendRuns(text, runs, size);
            }

            previous = block;
        }

        return (Encoding.Latin1.GetBytes(text.Append('}').ToString()), used.Count == 0 ? null : Encoding.ASCII.GetBytes(string.Join(',', used)));
    }

    private static void AppendRuns(StringBuilder text, IEnumerable<RtfRun> runs, int size, bool bold = false, bool italic = false, int font = 0)
    {
        foreach (var (value, style) in runs)
        {
            var codes = $"\\f{font}\\fs{size}\\b{(bold || style.Bold ? 1 : 0)}\\i{(italic || style.Italic ? 1 : 0)} ";
            text.Append(style.Link is null
                ? $"{{{codes}{Escape(value)}}}"
                : $"{{\\field{{\\*\\fldinst HYPERLINK \"{Escape(style.Link)}\"}}{{\\fldrslt{codes}{Escape(value)}}}}}");
        }
    }

    private static void AppendListItem(StringBuilder text, MarkdownBlock block, bool continues, int size)
    {
        // Kolejne elementy tej samej listy Scrivener zapisuje bez \pard.
        text.Append(CultureInfo.InvariantCulture, $"{(continues
            ? "\\plain "
            : $"\\pard\\plain \\tx{Indent(block.Level) - 485}\\tx{Indent(block.Level)}\\li{Indent(block.Level)}\\fi-500\\ltrch\\loch \\ls{block.List}")}\\ilvl{block.Level}");
        text.Append(CultureInfo.InvariantCulture,
            $"{{\\listtext\t\\f0\\fs{size}\\b0\\i0 {(block.Kind == BlockKind.Bullet ? "\\uc0\\u8226 " : $"{block.Number}.")}\t}}");
        AppendRuns(text, block.Runs, size);
    }

    /// <summary>Definicje list. Każda lista, także zagnieżdżona, ma własną, więc numeracja zaczyna się tam od nowa.</summary>
    private static string ListTables(IReadOnlyList<MarkdownBlock> blocks, int size)
    {
        List<MarkdownBlock> lists = [.. blocks.Where(b => b.List > 0).DistinctBy(b => b.List)];
        if (lists.Count == 0)
        {
            return "";
        }

        var table = new StringBuilder("{\\*\\listtable");
        var overrides = new StringBuilder("{\\*\\listoverridetable");
        foreach (var list in lists)
        {
            table.Append(CultureInfo.InvariantCulture, $"\n{{\\list\\listtemplateid{list.List}\\listhybrid");
            for (var level = 0; level <= list.Level; level++)
            {
                var (format, start, marker, content) = list.Kind == BlockKind.Bullet
                    ? (23, 1, "\\{disc\\}", $"{{\\leveltext\\leveltemplateid{level + 1}\\'01\\loch\\af0\\hich\\af0\\dbch\\af0\\uc1\\u8226\\'95;}}{{\\levelnumbers;}}")
                    : (0, level == list.Level ? list.Number : 1, "\\{decimal\\}.", $"{{\\leveltext\\leveltemplateid{level + 1}\\'02\\'{level:x2}.;}}{{\\levelnumbers\\'01;}}");
                table.Append(CultureInfo.InvariantCulture,
                    $"\n{{\\listlevel\\levelnfc{format}\\levelnfcn{format}\\leveljc0\\leveljcn0\\levelfollow0\\levelstartat{start}\\levelspace360\\levelindent0")
                    .Append(CultureInfo.InvariantCulture,
                    $"{{\\*\\levelmarker {marker}}}{content}\\f0\\fs{size}\\b0\\i0\\fi-500\\li{Indent(level)}\\lin{Indent(level)}}}");
            }

            table.Append(CultureInfo.InvariantCulture, $"{{\\listname ;}}\\listid{list.List}}}");
            overrides.Append(CultureInfo.InvariantCulture, $"{{\\listoverride\\listid{list.List}\\listoverridecount0\\ls{list.List}}}");
        }

        return $"{table}}}\n{overrides}}}\n";
    }

    private static int Indent(int level) => 720 * (level + 1);

    /// <summary>Dopisuje czcionkę do tabeli czcionek. Zwraca też jej numer.</summary>
    private static (string Header, int Number) WithFont(string header, string name)
    {
        var table = GroupEnd(header, header.IndexOf("{\\fonttbl", StringComparison.Ordinal));
        var number = 1 + FontNumber().Matches(header[..table]).Max(m => int.Parse(m.ValueSpan[3..], CultureInfo.InvariantCulture));
        return (header.Insert(table, $"{{\\f{number}\\fmodern\\fcharset238\\fprq2 {name};}}"), number);
    }

    private static string WithoutGroup(string rtf, string opening)
    {
        var start = rtf.IndexOf(opening, StringComparison.Ordinal);
        return start < 0 ? rtf : rtf.Remove(start, GroupEnd(rtf, start) + 1 - start);
    }

    /// <summary>Miejsce nawiasu zamykającego grupę, która zaczyna się w <paramref name="start"/>.</summary>
    private static int GroupEnd(string rtf, int start)
    {
        var depth = 0;
        for (var i = start; i < rtf.Length; i++)
        {
            switch (rtf[i])
            {
                case '\\':
                    i++;
                    break;
                case '{':
                    depth++;
                    break;
                case '}' when --depth == 0:
                    return i;
            }
        }

        throw new InvalidDataException("RTF jest ucięty (niezamknięta grupa).");
    }

    private static string? Header(string? rtf)
    {
        var end = rtf?.IndexOf("\\pard", StringComparison.Ordinal) ?? -1;
        return end > 0 && rtf!.StartsWith("{\\rtf", StringComparison.Ordinal) && rtf.Contains("{\\f0", StringComparison.Ordinal) ? rtf[..end] : null;
    }

    private static string Escape(string text)
    {
        var result = new StringBuilder();
        foreach (var c in text)
        {
            switch (c)
            {
                case '\\' or '{' or '}':
                    result.Append('\\').Append(c);
                    break;
                case '\t':
                    result.Append("\\tab ");
                    break;
                case < ' ':
                    break;
                case < '\u007F':
                    result.Append(c);
                    break;
                default:
                    result.Append(CultureInfo.InvariantCulture, $"\\u{(int)c}\\'3F");
                    break;
            }
        }

        return result.ToString();
    }

    [GeneratedRegex(@"\\fs\d+(?=[^{}]*\z)")]
    private static partial Regex FontSize();

    [GeneratedRegex(@"\{\\f\d{1,4}")]
    private static partial Regex FontNumber();
}
