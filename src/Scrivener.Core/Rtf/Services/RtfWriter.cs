using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

using Scrivener.Core.Rtf.Abstractions;
using Scrivener.Core.Rtf.Models;
using Scrivener.Core.Text.Abstractions;
using Scrivener.Core.Text.Models;


namespace Scrivener.Core.Rtf.Services;

/// <summary>Creates RTF laid out like Scrivener's (docs/FORMAT.md, 3.2) and appends to existing RTF, keeping its content byte for byte.</summary>
public sealed partial class RtfWriter : IRtfWriter
{
    private readonly IMarkdownParser _markdown;

    public RtfWriter(IMarkdownParser markdown)
    {
        ArgumentNullException.ThrowIfNull(markdown);

        _markdown = markdown;
    }

    // The color of Scrivener's own yellow highlighter.
    private const string HighlightColor = "\\red255\\green250\\blue145;";

    private const string DefaultHeader =
        "{\\rtf1\\ansi\\ansicpg1252\\uc1\\deff0\n{\\fonttbl{\\f0\\fnil\\fcharset238\\fprq2 Calibri;}}\n" +
        "{\\colortbl;\\red0\\green0\\blue0;\\red255\\green255\\blue255;}\n\\paperw12240\\paperh15840\\margl1800\\margr1800\\margt1440\\margb1440\\f0\\fs24\\cf0\n";


    /// <summary>
    /// Appends paragraphs at the end of a document. When there is no document, creates one with the header (fonts, colors, page)
    /// copied from <paramref name="headerSource"/>.
    /// </summary>
    public byte[] Append(byte[]? document, byte[]? headerSource, IEnumerable<PlainParagraph> paragraphs)
    {
        // Latin1 maps bytes to characters one to one, so it does not change the existing content.
        var existing = document is null ? null : Encoding.Latin1.GetString(document).TrimEnd();
        if (existing is not null && !existing.EndsWith('}'))
        {
            throw new InvalidDataException("The RTF does not end with a closed group.");
        }

        var header = Header(existing) ?? Header(headerSource is null ? null : Encoding.Latin1.GetString(headerSource)) ?? DefaultHeader;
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
    /// Turns Markdown into a new document with the header copied from <paramref name="headerSource"/>.
    /// <c>Styles</c> is the content of <c>content.styles</c>, or <c>null</c> when the document uses no styles.
    /// </summary>
    public MarkdownRtf FromMarkdown(string markdown, byte[]? headerSource, StyleSheet sheet, Func<string, RtfImage?>? images = null)
    {
        var blocks = _markdown.Parse(markdown, sheet);
        var header = WithoutGroup(WithoutGroup(
            Header(headerSource is null ? null : Encoding.Latin1.GetString(headerSource)) ?? DefaultHeader, "{\\*\\listtable"), "{\\*\\listoverridetable");
        var size = FontSize().Match(header) is { Success: true } match ? int.Parse(match.ValueSpan[3..], CultureInfo.InvariantCulture) : 24;
        var tables = ListTables(blocks, size);
        List<RtfRun> inline = [.. blocks.SelectMany(b => b.Runs.Concat(b.Cells.SelectMany(c => c)))];
        var spans = inline.Any(r => r.Style.Code);
        var codeFont = 0;
        if (spans || blocks.Any(b => b.Kind == BlockKind.Code))
        {
            (header, codeFont) = WithFont(header, (spans ? sheet.CodeSpan : sheet.CodeBlock)?.Font ?? "Consolas");
        }

        var border = Math.Min(3, Colors().Match(header).Value.Count(c => c == ';') - 1);
        var highlight = 0;
        if (inline.Any(r => r.Style.Highlight))
        {
            (header, highlight) = WithHighlightColor(header);
        }

        var page = header.IndexOf("\\paperw", StringComparison.Ordinal);
        var text = new StringBuilder(tables.Length == 0 ? header : page < 0 ? header + tables : header.Insert(page, tables));
        var used = new List<string>();
        var columns = 0;
        MarkdownBlock? previous = null;
        foreach (var block in blocks)
        {
            // A table row ends the paragraph by itself.
            text.Append(previous switch { null => "", { Kind: BlockKind.Row } => "\n", _ => "\n\\par" });
            var style = block.Kind switch
            {
                BlockKind.Heading => sheet.Heading(block.Level),
                BlockKind.Quote => sheet.BlockQuote,
                BlockKind.Code => sheet.CodeBlock,
                _ => null,
            };
            if (block.Kind == BlockKind.Row)
            {
                columns = block.Number == 0 ? block.Cells.Count : columns;
                AppendRow(block, Math.Max(border, 0));
            }
            else if (block.Kind is BlockKind.Bullet or BlockKind.Number)
            {
                text.Append(ListItemStart(block, continues: previous?.List == block.List, size));
                AppendRuns(block.Runs, size);
            }
            else if (style is not null)
            {
                var index = StyleIndex(style);
                var (open, close) = block.Kind == BlockKind.Heading
                    ? ($"<$Scr_Ps::{index}><$Scr_H::{block.Level}>", $"<!$Scr_H::{block.Level}><!$Scr_Ps::{index}>")
                    : ($"<$Scr_Ps::{index}>", $"<!$Scr_Ps::{index}>");
                text.Append("\\pard\\plain ").Append(style.ParagraphCodes).Append("\\ltrch\\loch ");
                AppendRuns([new RtfRun(open, default), .. block.Runs, new RtfRun(close, default)], style.FontSize ?? size, style.Bold, style.Italic,
                    block.Kind == BlockKind.Code ? codeFont : 0);
            }
            else
            {
                // When the project lacks the style, headings and quotes stay literal, with their markers.
                var runs = block.Kind == BlockKind.Paragraph ? block.Runs : _markdown.Inline(block.Source, sheet.CodeSpan is not null);
                text.Append("\\pard\\plain \\sa120\\ltrch\\loch ");
                AppendRuns(runs, size);
            }

            previous = block;
        }

        if (previous?.Kind == BlockKind.Row)
        {
            text.Append("\n\\pard\\plain \\ltrch\\loch ");
        }

        return new MarkdownRtf(Encoding.Latin1.GetBytes(text.Append('}').ToString()), used.Count == 0 ? null : Encoding.ASCII.GetBytes(string.Join(',', used)));

        int StyleIndex(TextStyle style)
        {
            if (!used.Contains(style.Id))
            {
                used.Add(style.Id);
            }

            return used.IndexOf(style.Id);
        }

        void AppendRuns(IEnumerable<RtfRun> runs, int fontSize, bool bold = false, bool italic = false, int font = 0)
        {
            foreach (var (value, style) in runs)
            {
                if (style.Image is { } key)
                {
                    var image = images?.Invoke(key);
                    text.Insert(text.Length, image is null ? $"{{\\f{font}\\fs{fontSize} {Escape($"![](scrivimg://{key})")}}}" : Picture(image), value.Length);
                    continue;
                }

                var (runFont, runSize, content) = (font, fontSize, value);
                if (style.Code && sheet.CodeSpan is { } span)
                {
                    var index = StyleIndex(span);
                    (runFont, runSize, content) = (codeFont, span.FontSize ?? fontSize, $"<$Scr_Cs::{index}>{value}<!$Scr_Cs::{index}>");
                }

                var codes = $"\\f{runFont}\\fs{runSize}\\b{(bold || style.Bold ? 1 : 0)}\\i{(italic || style.Italic ? 1 : 0)}" +
                    (style.Strikethrough ? "\\strike\\strikec0" : "") + (style.Highlight ? $"\\cb{highlight}\\highlight{highlight}" : "") + " ";
                text.Append(style.Link is null
                    ? $"{{{codes}{Escape(content)}}}"
                    : $"{{\\field{{\\*\\fldinst HYPERLINK \"{Escape(style.Link)}\"}}{{\\fldrslt{codes}{Escape(content)}}}}}");
            }
        }

        // Laid out as in a Scrivener file: the row definition before the cells and once more before \row.
        void AppendRow(MarkdownBlock row, int color)
        {
            var width = 8640 / columns;
            var side = $"\\brdrs\\brdrw20\\brdrcf{color} ";
            var definition = $"\\trowd\\trgaph0 \\trautofit1{(row.IsLastRow ? "\\lastrow" : "")} \\trbrdrt\\brdrnil \\trbrdrr\\brdrnil \\trbrdrl\\brdrnil \n" + string.Join("\n\n",
                Enumerable.Range(1, columns).Select(c =>
                    $"\\clvertalt \\clshdrawnil\\clbrdrt{side}\\clbrdrr{side}\\clbrdrb{side}\\clbrdrl{side}\\cellx{width * c}")) + "\n";
            text.Append(definition);
            for (var c = 0; c < columns; c++)
            {
                text.Append("\n\\pard\\plain \\intbl\\itap1");
                AppendRuns(c < row.Cells.Count ? row.Cells[c] : [], size, bold: row.Number == 0);
                text.Append("\\cell ");
            }

            text.Append("{\n").Append(definition).Append("\\row}\\pard");
        }
    }

    private static string ListItemStart(MarkdownBlock block, bool continues, int size)
    {
        var text = new StringBuilder();
        // Scrivener writes the following items of the same list without \pard.
        text.Append(CultureInfo.InvariantCulture, $"{(continues
            ? "\\plain "
            : $"\\pard\\plain \\tx{Indent(block.Level) - 485}\\tx{Indent(block.Level)}\\li{Indent(block.Level)}\\fi-500\\ltrch\\loch \\ls{block.List}")}\\ilvl{block.Level}");
        text.Append(CultureInfo.InvariantCulture,
            $"{{\\listtext\t\\f0\\fs{size}\\b0\\i0 {(block.Kind == BlockKind.Bullet ? "\\uc0\\u8226 " : $"{block.Number}.")}\t}}");
        return text.ToString();
    }

    /// <summary>List definitions. Every list, nested ones too, has its own, so numbering starts over there.</summary>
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

    /// <summary>Adds a font to the font table. Also returns its number.</summary>
    private static (string Header, int Number) WithFont(string header, string name)
    {
        var table = GroupEnd(header, header.IndexOf("{\\fonttbl", StringComparison.Ordinal));
        var number = 1 + FontNumber().Matches(header[..table]).Max(m => int.Parse(m.ValueSpan[3..], CultureInfo.InvariantCulture));
        return (header.Insert(table, $"{{\\f{number}\\fmodern\\fcharset238\\fprq2 {name};}}"), number);
    }

    /// <summary>Adds the highlight color to the color table, unless it is there. Also returns its number.</summary>
    private static (string Header, int Number) WithHighlightColor(string header)
    {
        if (Colors().Match(header) is not { Success: true } table)
        {
            var fonts = GroupEnd(header, header.IndexOf("{\\fonttbl", StringComparison.Ordinal)) + 1;
            return (header.Insert(fonts, $"\n{{\\colortbl;{HighlightColor}}}"), 1);
        }

        // The table starts with the default color, which has number 0 and no codes.
        var known = table.Value.IndexOf(HighlightColor, StringComparison.Ordinal);
        return known >= 0
            ? (header, table.Value[..known].Count(c => c == ';'))
            : (header.Insert(table.Index + table.Length - 1, HighlightColor), table.Value.Count(c => c == ';'));
    }

    private static string Picture(RtfImage image)
    {
        var (width, height) = image.Size;
        return $"{{\\*\\shppict{{\\pict\\picw{image.Width}\\pich{image.Height}\\picwgoal{width}\\pichgoal{height}" +
            $"\\{(image.IsPng ? "png" : "jpeg")}blip {Convert.ToHexStringLower(image.Content)}}}}}";
    }

    private static string WithoutGroup(string rtf, string opening)
    {
        var start = rtf.IndexOf(opening, StringComparison.Ordinal);
        return start < 0 ? rtf : rtf.Remove(start, GroupEnd(rtf, start) + 1 - start);
    }

    /// <summary>Position of the brace that closes the group starting at <paramref name="start"/>.</summary>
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

        throw new InvalidDataException("The RTF is truncated (unclosed group).");
    }

    private static string? Header(string? rtf)
    {
        // A document may start with a table.
        var end = rtf is not null && BodyStart().Match(rtf) is { Success: true } body ? body.Index : -1;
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

    [GeneratedRegex(@"\\(?:pard|trowd)(?![a-z])")]
    private static partial Regex BodyStart();

    [GeneratedRegex(@"\{\\colortbl[^{}]*\}")]
    private static partial Regex Colors();

    [GeneratedRegex(@"\{\\f\d{1,4}")]
    private static partial Regex FontNumber();
}