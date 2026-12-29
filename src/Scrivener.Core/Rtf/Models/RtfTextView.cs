using System.Text.RegularExpressions;

namespace Scrivener.Core.Rtf.Models;

/// <summary>
/// The text in the form in which a passage is searched for: one line feed between paragraphs, whatever the document has there
/// (trailing spaces, empty paragraphs, a tab as the first line indent).
/// </summary>
internal sealed partial class RtfTextView
{
    public RtfTextView(RtfTextMap map)
    {
        Map = map;
        List<int> visible = [.. Enumerable.Range(0, map.Units.Count)
            .Where(i => map.Units[i].Kind != RtfUnitKind.Marker && map.Units[i].Value != RtfDocument.ImageCharacter)];
        var raw = string.Concat(visible.Select(i => map.Units[i].Value));
        var end = raw.TrimEnd().Length;
        var position = raw.Length - raw.TrimStart().Length;
        var elements = new List<RtfTextElement>();
        var layouts = new List<string>();
        foreach (Match match in GapPattern().Matches(raw).Where(m => m.Index >= position && m.Index < end))
        {
            Copy(match.Index);
            position = match.Index + match.Length;
            elements.Add(new RtfTextElement('\n', visible[match.Index], visible[position - 1]));
            if (Enumerable.Range(match.Index, match.Length).Any(i => map.Units[visible[i]].Kind == RtfUnitKind.Break))
            {
                layouts.Add(string.Concat(match.Value.Where(c => c is '\n' or '\t')).TrimStart('\t'));
            }
        }

        Copy(end);
        Elements = elements;
        Text = string.Concat(elements.Select(e => e.Value));
        Gap = layouts.CountBy(g => g).OrderByDescending(g => g.Value).Select(g => g.Key).FirstOrDefault("\n");

        void Copy(int to)
        {
            for (; position < to; position++)
            {
                elements.Add(new RtfTextElement(raw[position], visible[position], visible[position]));
            }
        }
    }

    public RtfTextMap Map { get; }

    public string Text { get; }

    /// <summary>One element for every character of <see cref="Text"/>.</summary>
    public IReadOnlyList<RtfTextElement> Elements { get; }

    /// <summary>What a new paragraph starts with, so that it looks like the others: the most common gap between the paragraphs of the document.</summary>
    public string Gap { get; }

    /// <summary>Puts a text given from outside into the same form.</summary>
    public static string Normalize(string text) => GapPattern().Replace(text.ReplaceLineEndings("\n"), "\n");

    [GeneratedRegex(@"(?:[^\S\n]*\n)+[^\S\n]*")]
    private static partial Regex GapPattern();
}