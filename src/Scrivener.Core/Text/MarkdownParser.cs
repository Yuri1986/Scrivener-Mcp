using System.Globalization;
using System.Text.RegularExpressions;
using Scrivener.Core.Rtf;

namespace Scrivener.Core.Text;

internal enum BlockKind
{
    Paragraph,
    Heading,
    Quote,
    Bullet,
    Number,
    Code,
}

/// <summary>
/// Akapit Markdown. <c>Level</c> to poziom nagłówka od 1 albo zagnieżdżenia listy od 0, <c>List</c> numer listy
/// (zagnieżdżona ma własny), a <c>Number</c> numer elementu listy numerowanej.
/// </summary>
internal sealed record MarkdownBlock(BlockKind Kind, string Source, IReadOnlyList<RtfRun> Runs, int Level = 0, int List = 0, int Number = 0)
{
    /// <summary>Pierwszy wiersz źródła, od 0.</summary>
    public int FirstLine { get; init; }

    /// <summary>Ostatni wiersz źródła; dalszy ciąg elementu listy może zajmować kilka.</summary>
    public int LastLine { get; init; }
}

/// <summary>
/// Podzbiór Markdown: akapity, nagłówki, listy, cytaty, bloki kodu, pogrubienie, kursywa i linki. Każdy niepusty wiersz to osobny akapit,
/// żeby nie łączyć wierszy, które autor rozdzielił. Składnia spoza podzbioru zostaje w tekście dosłownie.
/// </summary>
internal static partial class MarkdownParser
{
    private const int MaxListLevel = 8;
    private const string Escapable = "\\`*_{}[]()#+-.!>|~";

    private sealed class OpenList(int indent, bool numbered, int id, int number)
    {
        public int Indent => indent;

        public bool Numbered => numbered;

        public int Id => id;

        public int Next { get; set; } = number;
    }

    /// <param name="markdown">Treść.</param>
    /// <param name="codeBlocks">Czy bloki kodu mają swój styl. Wtedy znika ich ogrodzenie, a bez stylu zostają dosłownie.</param>
    public static IReadOnlyList<MarkdownBlock> Parse(string markdown, bool codeBlocks)
    {
        var blocks = new List<MarkdownBlock>();
        var lists = new Stack<OpenList>();
        var listCount = 0;
        string? fence = null;
        MarkdownBlock? opened = null;
        var fenceIndex = 0;
        var number = 0;
        foreach (var raw in markdown.ReplaceLineEndings("\n").Split('\n'))
        {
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

            if (Fence().Match(text) is { Success: true } opening)
            {
                lists.Clear();
                fence = opening.Groups["fence"].Value;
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
                // Wcięty wiersz pod elementem listy to jego dalszy ciąg.
                blocks[^1] = blocks[^1] with { Runs = [.. blocks[^1].Runs, new RtfRun(" ", default), .. Inline(text)], LastLine = number - 1 };
            }
            else
            {
                lists.Clear();
                blocks.Add(Heading().Match(text) is { Success: true } heading
                    ? new MarkdownBlock(BlockKind.Heading, text, Inline(heading.Groups["text"].Value), heading.Groups["marks"].Length)
                    : text[0] == '>'
                        ? new MarkdownBlock(BlockKind.Quote, text, Inline(text[1..].Trim()))
                        : new MarkdownBlock(BlockKind.Paragraph, text, Inline(text)));
            }
        }

        // Ogrodzenie należy do pierwszego i ostatniego wiersza kodu. Pusty blok nie miałby czego pokazać, więc zostaje dosłownie.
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
                list.Numbered ? BlockKind.Number : BlockKind.Bullet, item.Value.Trim(), Inline(item.Groups["text"].Value),
                lists.Count - 1, list.Id, list.Next++));
        }

        static MarkdownBlock Literal(string text) => new(BlockKind.Paragraph, text, [new RtfRun(text, default)]);
    }

    internal static IReadOnlyList<RtfRun> Inline(string text)
    {
        var runs = new RunBuilder();
        Inline(text, default, runs);
        return runs.Build();
    }

    private static void Inline(string text, RtfStyle style, RunBuilder runs)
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
                Copy(code);
            }
            else if (c == '!' && Link().Match(text, i + 1) is { Success: true } image)
            {
                Copy(image.Index + image.Length);
            }
            else if (c == '[' && style.Link is null && Link().Match(text, i) is { Success: true } link)
            {
                Inline(link.Groups["text"].Value, style with { Link = link.Groups["url"].Value }, runs);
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

                Inline(text[(i + size)..close], style with { Bold = style.Bold || size >= 2, Italic = style.Italic || size != 2 }, runs);
                i = close + size;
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

    /// <summary>Długość wyróżnienia (1 kursywa, 2 pogrubienie, 3 oba) i miejsce jego zamknięcia; 0 = to zwykłe znaki.</summary>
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

    /// <summary>Ogrodzenie bloku kodu otwieranego w tym wierszu; <c>null</c>, gdy wiersz go nie otwiera.</summary>
    internal static string? FenceOf(string line) => Fence().Match(line.TrimStart()) is { Success: true } match ? match.Groups["fence"].Value : null;

    [GeneratedRegex(@"^(?<fence>`{3,}|~{3,})")]
    private static partial Regex Fence();

    [GeneratedRegex(@"^([-*_])(\s*\1){2,}$")]
    private static partial Regex Rule();

    [GeneratedRegex(@"^(?<indent>[ \t]*)(?:[-*+]|(?<number>\d{1,9})[.)])[ \t]+(?<text>.+)$")]
    private static partial Regex ListItem();

    [GeneratedRegex(@"^(?<marks>#{1,6})[ \t]+(?<text>.+?)(?:[ \t]+#+)?$")]
    private static partial Regex Heading();

    // Względny adres nie działa w Scrivenerze jako link, więc zostaje tekstem.
    [GeneratedRegex(@"\G\[(?<text>[^\[\]]+)\]\((?<url>(?:https?://|mailto:|scrivlnk://)(?:[^\s()""\\{}]|\([^\s()""\\{}]*\))+)\)")]
    private static partial Regex Link();
}
