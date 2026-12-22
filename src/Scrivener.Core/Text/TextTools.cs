using System.Text;
using System.Text.RegularExpressions;

namespace Scrivener.Core.Text;

public static partial class TextTools
{
    /// <summary>Liczy słowa tak jak pasek pod edytorem Scrivenera (docs/FORMAT.md, 7).</summary>
    public static int CountWords(string text) => Words().Count(text);

    public static IEnumerable<string> Sentences(string text) =>
        text.Split('\n').SelectMany(p => SentenceBreaks().Split(p)).Select(s => s.Trim()).Where(s => s.Length > 0);

    /// <summary>
    /// Wzorzec wzmianki: termin od początku słowa, z dowolną końcówką („Borys” obejmie „Borysem”,
    /// ale „łódź” nie obejmie „łodzi”, bo zmienia się temat słowa), albo dokładnie całe słowo.
    /// </summary>
    public static Regex MentionPattern(string term, bool wholeWord, bool caseSensitive) => new(
        @"(?<![\p{L}\p{N}])" + Regex.Escape(term.Trim().Normalize(NormalizationForm.FormC)) + (wholeWord ? @"(?![\p{L}\p{N}])" : ""),
        RegexOptions.CultureInvariant | (caseSensitive ? RegexOptions.None : RegexOptions.IgnoreCase));

    [GeneratedRegex(@"[\p{L}\p{M}\p{N}]+(?:[.,'’-][\p{L}\p{M}\p{N}]+)*")]
    private static partial Regex Words();

    [GeneratedRegex(@"(?<=[.!?…][""”’»)]*)\s+(?=[^\p{Ll}\s])")]
    private static partial Regex SentenceBreaks();
}
