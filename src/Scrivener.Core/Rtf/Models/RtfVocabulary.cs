using System.Collections.Frozen;

namespace Scrivener.Core.Rtf.Models;

/// <summary>What the RTF words and Scrivener's text markers mean (docs/FORMAT.md, 3.2 and 3.3), for every reader of RTF.</summary>
internal static class RtfVocabulary
{
    /// <summary>
    /// Scrivener's markers in the text. Scr_H is the heading level and Scr_Ps the style number from content.styles. Other styles are skipped.
    /// </summary>
    public const string MarkerPattern =
        @"(?<start>\{\\Scrv_annot(?:\s*\\color=\{[^}]*\})?\s*\\text=)|(?<end>\s?\\end_Scrv_annot\})|<!?\$Scr_(?<style>\w+)::(?<number>\d{1,9})>";

    /// <summary>Words that stand for one character.</summary>
    public static readonly FrozenDictionary<string, char> Characters = new Dictionary<string, char>
    {
        ["line"] = '\n',
        ["emdash"] = '—',
        ["endash"] = '–',
        ["bullet"] = '•',
        ["lquote"] = '‘',
        ["rquote"] = '’',
        ["ldblquote"] = '“',
        ["rdblquote"] = '”',
    }.ToFrozenDictionary(StringComparer.Ordinal);

    /// <summary>Groups that are not part of the text, although nothing marks them as ignorable.</summary>
    public static readonly FrozenSet<string> SkippedGroups =
        new[] { "colortbl", "stylesheet", "info", "nonshppict", "header", "footer", "listtable", "listoverridetable" }.ToFrozenSet(StringComparer.Ordinal);

    /// <summary>Code pages of the <c>\fcharset</c> numbers.</summary>
    public static readonly FrozenDictionary<int, int> CodePages = new Dictionary<int, int>
    {
        [0] = 1252,
        [128] = 932,
        [129] = 949,
        [134] = 936,
        [136] = 950,
        [161] = 1253,
        [162] = 1254,
        [163] = 1258,
        [177] = 1255,
        [178] = 1256,
        [186] = 1257,
        [204] = 1251,
        [222] = 874,
        [238] = 1250,
    }.ToFrozenDictionary();
}