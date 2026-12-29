using System.Text;
using System.Text.RegularExpressions;

using Scrivener.Core.Text.Models;

namespace Scrivener.Core.Text.Services;

/// <summary>
/// Difference between two texts: first paragraph by paragraph, then word by word in the changed place.
/// A prose paragraph can be long, so pointing at the changed paragraph alone would not show the change.
/// </summary>
public sealed partial class TextDiff
{
    /// <summary>Above this many comparisons a detailed diff would take too much memory; the block is then shown as a whole.</summary>
    private const long MaxCells = 16_000_000;

    /// <summary>Below this similarity, word-by-word changes are unreadable.</summary>
    private const double MinSimilarity = 0.4;

    /// <summary>
    /// An empty result means identical texts. Lines: <c>- </c> removed, <c>+ </c> added, <c>~ </c> changed, with the insertions
    /// <c>[-removed-]</c> and <c>{+added+}</c>; <c>¶</c> is a paragraph boundary.
    /// </summary>
    public string Render(string before, string after)
    {
        if (before == after)
        {
            return "";
        }

        var output = new StringBuilder();
        var pieces = Compare(Lines(before), Lines(after));
        var index = 0;
        while (index < pieces.Count)
        {
            var end = index;
            var same = pieces[index].Kind == DiffKind.Same;
            while (end < pieces.Count && (pieces[end].Kind == DiffKind.Same) == same)
            {
                end++;
            }

            var block = pieces[index..end];
            if (same)
            {
                AppendContext(output, block, index > 0, end < pieces.Count);
            }
            else
            {
                AppendChange(output, Texts(block, DiffKind.Removed), Texts(block, DiffKind.Added));
            }

            index = end;
        }

        return output.ToString().TrimEnd('\n');
    }

    private static string[] Lines(string text) => text.Length == 0 ? [] : text.Split('\n');

    private static List<string> Texts(List<DiffPiece> pieces, DiffKind kind) => [.. pieces.Where(p => p.Kind == kind).Select(p => p.Text)];

    /// <summary>One unchanged paragraph around each difference; the rest are only counted.</summary>
    private static void AppendContext(StringBuilder output, List<DiffPiece> block, bool changeBefore, bool changeAfter)
    {
        var head = changeBefore ? 1 : 0;
        var tail = changeAfter ? 1 : 0;
        var hidden = block.Count - head - tail;
        for (var i = 0; i < block.Count; i++)
        {
            if (hidden <= 0 || i < head || i >= block.Count - tail)
            {
                output.Append("  ").Append(block[i].Text).Append('\n');
            }
            else if (i == head)
            {
                output.Append("  … unchanged paragraphs: ").Append(hidden).Append('\n');
            }
        }
    }

    private void AppendChange(StringBuilder output, List<string> removed, List<string> added)
    {
        if (removed.Count > 0 && added.Count > 0 && CompareWords(removed, added) is { } words)
        {
            AppendWords(output, words);
            return;
        }

        foreach (var line in removed)
        {
            output.Append("- ").Append(line).Append('\n');
        }

        foreach (var line in added)
        {
            output.Append("+ ").Append(line).Append('\n');
        }
    }

    private List<DiffPiece>? CompareWords(List<string> removed, List<string> added)
    {
        var pieces = CompareWords(string.Join('\n', removed), string.Join('\n', added));
        var common = 2.0 * pieces.Where(p => p.Kind == DiffKind.Same && !string.IsNullOrWhiteSpace(p.Text)).Sum(p => p.Text.Length);
        // An unchanged piece is in both texts.
        var total = common + pieces.Where(p => p.Kind != DiffKind.Same && !string.IsNullOrWhiteSpace(p.Text)).Sum(p => p.Text.Length);
        return total > 0 && common / total >= MinSimilarity ? Smooth(pieces) : null;
    }

    /// <summary>A space between two changed words belongs to the change, so that a changed sentence is a single insertion.</summary>
    private static List<DiffPiece> Smooth(List<DiffPiece> pieces)
    {
        var result = new List<DiffPiece>();
        for (var i = 0; i < pieces.Count; i++)
        {
            if (i > 0 && i < pieces.Count - 1 && pieces[i] is { Kind: DiffKind.Same, Text: " " }
                && pieces[i - 1].Kind != DiffKind.Same && pieces[i + 1].Kind != DiffKind.Same)
            {
                result.Add(new DiffPiece(DiffKind.Removed, " "));
                result.Add(new DiffPiece(DiffKind.Added, " "));
            }
            else
            {
                result.Add(pieces[i]);
            }
        }

        return result;
    }

    private static void AppendWords(StringBuilder output, List<DiffPiece> pieces)
    {
        output.Append("~ ");
        var index = 0;
        while (index < pieces.Count)
        {
            if (pieces[index].Kind == DiffKind.Same)
            {
                output.Append(pieces[index].Text == "\n" ? "\n~ " : pieces[index].Text);
                index++;
                continue;
            }

            var end = index;
            while (end < pieces.Count && pieces[end].Kind != DiffKind.Same)
            {
                end++;
            }

            var block = pieces[index..end];
            AppendMarked("[-", string.Concat(Texts(block, DiffKind.Removed)), "-]");
            AppendMarked("{+", string.Concat(Texts(block, DiffKind.Added)), "+}");
            index = end;
        }

        output.Append('\n');

        void AppendMarked(string open, string text, string close)
        {
            if (text.Length > 0)
            {
                output.Append(open).Append(text.Replace("\n", "¶", StringComparison.Ordinal)).Append(close);
            }
        }
    }

    /// <summary>Compares word by word. Punctuation marks, spaces and line feeds are pieces of their own.</summary>
    public List<DiffPiece> CompareWords(string before, string after)
    {
        return Compare(Words(before), Words(after));

        static string[] Words(string text) => [.. Tokens().Matches(text).Select(m => m.Value)];
    }

    /// <summary>Longest common subsequence, after cutting off the common beginning and end.</summary>
    public List<DiffPiece> Compare(string[] before, string[] after)
    {
        var start = 0;
        while (start < before.Length && start < after.Length && before[start] == after[start])
        {
            start++;
        }

        var end = 0;
        while (end < before.Length - start && end < after.Length - start && before[^(end + 1)] == after[^(end + 1)])
        {
            end++;
        }

        var result = before[..start].Select(t => new DiffPiece(DiffKind.Same, t)).ToList();
        CompareMiddle(result, before.AsSpan(start..^end), after.AsSpan(start..^end));
        result.AddRange(before[^end..].Select(t => new DiffPiece(DiffKind.Same, t)));
        return result;
    }

    private static void CompareMiddle(List<DiffPiece> result, ReadOnlySpan<string> before, ReadOnlySpan<string> after)
    {
        int i = 0, j = 0;
        if ((before.Length + 1L) * (after.Length + 1L) <= MaxCells)
        {
            var common = new int[before.Length + 1, after.Length + 1];
            for (var x = before.Length - 1; x >= 0; x--)
            {
                for (var y = after.Length - 1; y >= 0; y--)
                {
                    common[x, y] = before[x] == after[y] ? common[x + 1, y + 1] + 1 : Math.Max(common[x + 1, y], common[x, y + 1]);
                }
            }

            while (i < before.Length && j < after.Length)
            {
                if (before[i] == after[j])
                {
                    result.Add(new DiffPiece(DiffKind.Same, before[i++]));
                    j++;
                }
                else if (common[i + 1, j] >= common[i, j + 1])
                {
                    result.Add(new DiffPiece(DiffKind.Removed, before[i++]));
                }
                else
                {
                    result.Add(new DiffPiece(DiffKind.Added, after[j++]));
                }
            }
        }

        while (i < before.Length)
        {
            result.Add(new DiffPiece(DiffKind.Removed, before[i++]));
        }

        while (j < after.Length)
        {
            result.Add(new DiffPiece(DiffKind.Added, after[j++]));
        }
    }

    [GeneratedRegex(@"\n|[^\S\n]+|[\p{L}\p{M}\p{N}]+|[^\s\p{L}\p{M}\p{N}]")]
    private static partial Regex Tokens();
}