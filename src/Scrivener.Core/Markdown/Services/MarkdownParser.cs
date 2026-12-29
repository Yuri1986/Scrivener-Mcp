using System.Globalization;
using System.Text.RegularExpressions;

using Scrivener.Core.Markdown.Models;
using Scrivener.Core.Rtf.Models;
using Scrivener.Core.Rtf.Services;
using Scrivener.Core.Text.Models;


namespace Scrivener.Core.Markdown.Services;

/// <summary>
/// A subset of Markdown: paragraphs, headings, lists, quotes, code blocks, bold, italics, strikethrough, highlights and links. Every
/// non-empty line is a separate paragraph, so that lines the author kept apart are not joined. Syntax outside the subset stays in the
/// text literally.
/// </summary>
public sealed partial class MarkdownParser
{
    private const int MaxListLevel = 8;
    private const string Escapable = "\\`*_{}[]()#+-.!>|~";

    private sealed class OpenList
    {
        public OpenList(int indent, bool numbered, int id, int number)
        {
            Indent = indent;
            Numbered = numbered;
            Id = id;
            Next = number;
        }

        public int Indent { get; }

        public bool Numbered { get; }

        public int Id { get; }

        public int Next { get; set; }
    }

    /// <param name="markdown">Content.</param>
    /// <param name="sheet">Project styles. Code without its style stays literal, including the fence.</param>
    public IReadOnlyList<MarkdownBlock> Parse(string markdown, StyleSheet sheet)
    {
        var blocks = new List<MarkdownBlock>();
        var lists = new Stack<OpenList>();
        var listCount = 0;
        string? fence = null;
        MarkdownBlock? opened = null;
        var fenceIndex = 0;
        var number = 0;
        var (codeBlocks, codeSpans) = (sheet.CodeBlock is not null, sheet.CodeSpan is not null);
        var lines = markdown.ReplaceLineEndings("\n").Split('\n');
        while (number < lines.Length)
        {
            if (fence is null && TableLength(i => number + i < lines.Length ? lines[number + i] : null) is var length and > 0)
            {
                AddTable(length);
                number += length;
                continue;
            }

            var raw = lines[number];
            var count = blocks.Count;
            var source = number++;
            ParseLine(raw);
            if (blocks.Count > count)
            {
                blocks[^1] = blocks[^1] with { FirstLine = source, LastLine = source };
            }
        }

        if (fence is not null)
        {
            CloseCode(null);
        }

        return blocks;

        void ParseLine(string raw)
        {
            var line = raw.TrimEnd();
            var text = line.TrimStart();
            if (fence is not null)
            {
                if (text != fence)
                {
                    blocks.Add(Literal(line) with { Kind = codeBlocks ? BlockKind.Code : BlockKind.Paragraph });
                    return;
                }

                fence = null;
                CloseCode(Literal(line));
                return;
            }

            if (text.Length == 0)
            {
                return;
            }

            if (CodeFence.Parse(text) is { } opening)
            {
                lists.Clear();
                fence = opening.Marker;
                fenceIndex = blocks.Count;
                opened = Literal(line) with { FirstLine = number - 1, LastLine = number - 1 };
            }
            else if (Rule().IsMatch(text) || text[0] is '|' or '<')
            {
                lists.Clear();
                blocks.Add(Literal(text));
            }
            else if (ListItem().Match(line) is { Success: true } item)
            {
                AddListItem(item);
            }
            else if (lists.Count > 0 && line.Length > text.Length && blocks[^1].Kind is BlockKind.Bullet or BlockKind.Number)
            {
                // An indented line under a list item is its continuation.
                blocks[^1] = blocks[^1] with { Runs = [.. blocks[^1].Runs, new RtfRun(" ", default), .. Runs(text, codeSpans)], LastLine = number - 1 };
            }
            else
            {
                lists.Clear();
                blocks.Add(Heading().Match(text) is { Success: true } heading
                    ? new MarkdownBlock(BlockKind.Heading, text, Runs(heading.Groups["text"].Value, codeSpans), heading.Groups["marks"].Length)
                    : text[0] == '>'
                        ? new MarkdownBlock(BlockKind.Quote, text, Runs(text[1..].Trim(), codeSpans))
                        : new MarkdownBlock(BlockKind.Paragraph, text, Runs(text, codeSpans)));
            }
        }

        void AddTable(int length)
        {
            lists.Clear();
            if (blocks.Count > 0 && blocks[^1].Kind == BlockKind.Row)
            {
                // Without an empty paragraph Scrivener would join two adjacent tables.
                blocks.Add(Literal("") with { FirstLine = number - 1, LastLine = number - 1 });
            }

            for (var i = 0; i < length; i++)
            {
                if (i != 1)
                {
                    var row = lines[number + i];
                    blocks.Add(new MarkdownBlock(BlockKind.Row, row, [], Number: i)
                    {
                        // The line with dashes belongs to the header.
                        FirstLine = number + i,
                        LastLine = number + (i == 0 ? 1 : i),
                        IsLastRow = i == length - 1 || length == 2,
                        Cells = [.. CellsOf(row).Select(c => Runs(c, codeSpans))],
                    });
                }
            }
        }

        // The fence belongs to the first and last line of the code. An empty block would have nothing to show, so it stays literal.
        void CloseCode(MarkdownBlock? closing)
        {
            if (codeBlocks && blocks.Skip(fenceIndex).Any(b => b.Source.Length > 0))
            {
                blocks[fenceIndex] = blocks[fenceIndex] with { FirstLine = opened!.FirstLine };
                blocks[^1] = blocks[^1] with { LastLine = number - 1 };
                return;
            }

            for (var i = fenceIndex; i < blocks.Count; i++)
            {
                blocks[i] = blocks[i] with { Kind = BlockKind.Paragraph };
            }

            blocks.Insert(fenceIndex, opened!);
            if (closing is not null)
            {
                blocks.Add(closing with { FirstLine = number - 1, LastLine = number - 1 });
            }
        }

        void AddListItem(Match item)
        {
            var indent = item.Groups["indent"].Value.Replace("\t", "    ", StringComparison.Ordinal).Length;
            var numbered = item.Groups["number"].Success;
            while (lists.Count > 0 && (indent < lists.Peek().Indent || (indent < lists.Peek().Indent + 2 && numbered != lists.Peek().Numbered)))
            {
                lists.Pop();
            }

            if (lists.Count == 0 || (indent >= lists.Peek().Indent + 2 && lists.Count <= MaxListLevel))
            {
                var first = numbered ? int.Parse(item.Groups["number"].ValueSpan, CultureInfo.InvariantCulture) : 0;
                lists.Push(new OpenList(indent, numbered, ++listCount, first));
            }

            var list = lists.Peek();
            blocks.Add(new MarkdownBlock(
                list.Numbered ? BlockKind.Number : BlockKind.Bullet, item.Value.Trim(), Runs(item.Groups["text"].Value, codeSpans),
                lists.Count - 1, list.Id, list.Next++));
        }

        static MarkdownBlock Literal(string text) => new(BlockKind.Paragraph, text, [new RtfRun(text, default)]);
    }

    /// <summary>
    /// Number of rows of the table that starts with the first line, including the dashes under the header; 0 when it is not a table.
    /// A table with a row longer than the header stays text, because wiki tools drop the extra cells.
    /// </summary>
    public int TableLength(Func<int, string?> line)
    {
        if (line(0)?.TrimStart() is not ['|', ..] header || line(1) is not { } rule || !TableRule().IsMatch(rule))
        {
            return 0;
        }

        var columns = CellsOf(header).Count;
        if (CellsOf(rule).Count != columns)
        {
            return 0;
        }

        var length = 2;
        while (line(length)?.TrimStart() is ['|', ..] row)
        {
            if (CellsOf(row).Count > columns)
            {
                return 0;
            }

            length++;
        }

        return length;
    }

    /// <summary>Cells of a <c>| a | b |</c> row without the <c>\|</c> escapes.</summary>
    private static List<string> CellsOf(string row)
    {
        var text = row.Trim()[1..];
        var cells = new List<string>();
        var start = 0;
        for (var i = 0; i < text.Length; i++)
        {
            if (text[i] == '\\')
            {
                i++;
            }
            else if (text[i] == '|')
            {
                Add(i);
                start = i + 1;
            }
        }

        if (start < text.Length)
        {
            Add(text.Length);
        }

        return cells;

        void Add(int end) => cells.Add(text[start..end].Trim().Replace("\\|", "|", StringComparison.Ordinal));
    }

    /// <summary>The formatting inside one line. A code span without its style in <paramref name="sheet"/> stays literal.</summary>
    public IReadOnlyList<RtfRun> Inline(string text, StyleSheet sheet)
    {
        ArgumentNullException.ThrowIfNull(sheet);

        return Runs(text, sheet.CodeSpan is not null);
    }

    private static IReadOnlyList<RtfRun> Runs(string text, bool codeSpans)
    {
        var runs = new RunBuilder();
        Inline(text, default, runs, codeSpans);
        return runs.Build();
    }

    private static void Inline(string text, RtfStyle style, RunBuilder runs, bool codeSpans)
    {
        var i = 0;
        while (i < text.Length)
        {
            var c = text[i];
            if (c == '\\' && i + 1 < text.Length && Escapable.Contains(text[i + 1], StringComparison.Ordinal))
            {
                runs.Append(text[i + 1], style);
                i += 2;
            }
            else if (c == '`' && CodeEnd(text, i) is var code and > 0)
            {
                var ticks = RunLength(text, i);
                var content = text[(i + ticks)..(code - ticks)];
                if (codeSpans && content.Trim().Length > 0)
                {
                    foreach (var value in content.Trim())
                    {
                        runs.Append(value, style with { Code = true });
                    }

                    i = code;
                }
                else
                {
                    Copy(code);
                }
            }
            else if (c == '!' && Image().Match(text, i) is { Success: true } picture)
            {
                runs.Append(RtfDocument.ImageCharacter, new RtfStyle { Image = picture.Groups["key"].Value });
                i += picture.Length;
            }
            else if (c == '!' && Link().Match(text, i + 1) is { Success: true } image)
            {
                Copy(image.Index + image.Length);
            }
            else if (c == '[' && style.Link is null && Link().Match(text, i) is { Success: true } link)
            {
                Inline(link.Groups["text"].Value, style with { Link = link.Groups["url"].Value }, runs, codeSpans);
                i += link.Length;
            }
            else if (c is '*' or '_')
            {
                var length = RunLength(text, i);
                var (size, close) = FindEmphasis(text, i, length);
                if (size == 0)
                {
                    Copy(i + length);
                    continue;
                }

                Inline(text[(i + size)..close], style with { Bold = style.Bold || size >= 2, Italic = style.Italic || size != 2 }, runs, codeSpans);
                i = close + size;
            }
            else if (c is '~' or '=')
            {
                var length = RunLength(text, i);
                if (FindPairClose(text, i, length) is not (> 0 and var close))
                {
                    Copy(i + length);
                    continue;
                }

                Inline(text[(i + 2)..close], c == '~' ? style with { Strikethrough = true } : style with { Highlight = true }, runs, codeSpans);
                i = close + 2;
            }
            else
            {
                Copy(i + 1);
            }
        }

        void Copy(int end)
        {
            for (; i < end; i++)
            {
                runs.Append(text[i], style);
            }
        }
    }

    /// <summary>Length of the emphasis (1 italic, 2 bold, 3 both) and the position where it closes; 0 = these are ordinary characters.</summary>
    private static (int Size, int Close) FindEmphasis(string text, int start, int length)
    {
        var after = start + length;
        if (length > 3 || after >= text.Length || char.IsWhiteSpace(text[after])
            || (text[start] == '_' && start > 0 && char.IsLetterOrDigit(text[start - 1])))
        {
            return default;
        }

        int[] sizes = length == 3 ? [3, 1, 2] : [length];
        foreach (var size in sizes)
        {
            if (FindClose(text, after, text[start], size) is var close and > 0)
            {
                return (size, close);
            }
        }

        return default;
    }

    /// <summary>Position where <c>~~</c> or <c>==</c> closes; -1 = these are ordinary characters.</summary>
    private static int FindPairClose(string text, int start, int length)
    {
        var from = start + length;
        if (length != 2 || from >= text.Length || char.IsWhiteSpace(text[from]))
        {
            return -1;
        }

        var i = from;
        while (i < text.Length)
        {
            if (text[i] == '\\')
            {
                i += 2;
            }
            else if (text[i] == '`' && CodeEnd(text, i) is var code and > 0)
            {
                i = code;
            }
            else if (text[i] == text[start])
            {
                // Four characters close one fragment and open the next one.
                var run = RunLength(text, i);
                if (run is 2 or 4 && !char.IsWhiteSpace(text[i - 1]))
                {
                    return i;
                }

                i += run;
            }
            else
            {
                i++;
            }
        }

        return -1;
    }

    private static int FindClose(string text, int from, char mark, int size)
    {
        var i = from;
        while (i < text.Length)
        {
            if (text[i] == '\\')
            {
                i += 2;
            }
            else if (text[i] == '`' && CodeEnd(text, i) is var code and > 0)
            {
                i = code;
            }
            else if (text[i] == mark)
            {
                var length = RunLength(text, i);
                var end = i + length;
                if (i > from && !char.IsWhiteSpace(text[i - 1]) && (length == size || length == 3)
                    && (mark != '_' || end == text.Length || !char.IsLetterOrDigit(text[end])))
                {
                    return end - size;
                }

                i = end;
            }
            else
            {
                i++;
            }
        }

        return -1;
    }

    private static int CodeEnd(string text, int start)
    {
        var length = RunLength(text, start);
        for (var i = start + length; i < text.Length; i++)
        {
            if (text[i] == '`')
            {
                var closing = RunLength(text, i);
                if (closing == length)
                {
                    return i + closing;
                }

                i += closing - 1;
            }
        }

        return -1;
    }

    private static int RunLength(string text, int start)
    {
        var end = start;
        while (end < text.Length && text[end] == text[start])
        {
            end++;
        }

        return end - start;
    }


    [GeneratedRegex(@"^\s*\|(?:\s*:?-+:?\s*\|)*(?:\s*:?-+:?\s*)?$")]
    private static partial Regex TableRule();

    [GeneratedRegex(@"^([-*_])(\s*\1){2,}$")]
    private static partial Regex Rule();

    [GeneratedRegex(@"^(?<indent>[ \t]*)" + MarkdownGrammar.ListMarker + "(?<text>.+)$")]
    private static partial Regex ListItem();

    [GeneratedRegex("^" + MarkdownGrammar.Heading + "$")]
    private static partial Regex Heading();

    // The server gives this address to an image whose file it has already found.
    [GeneratedRegex(@"\G!\[\]\(" + MarkdownGrammar.ImageScheme + @"(?<key>[^\s()]+)\)")]
    private static partial Regex Image();

    // A relative address does not work as a link in Scrivener, so it stays text.
    [GeneratedRegex(@"\G\[(?<text>[^\[\]]+)\]\((?<url>(?:https?://|mailto:|" + MarkdownGrammar.DocumentScheme + @")(?:[^\s()""\\{}]|\([^\s()""\\{}]*\))+)\)")]
    private static partial Regex Link();
}