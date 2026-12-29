using System.Text;
using System.Text.RegularExpressions;

using Scrivener.Core.Text.Models;

namespace Scrivener.Core.Text.Services;

/// <summary>Words, sentences and mentions in plain text.</summary>
public sealed partial class TextStatistics
{
    /// <summary>Counts words like the bar under Scrivener's editor (docs/FORMAT.md, 7).</summary>
    public int CountWords(string text) => Words().Count(text);

    public IEnumerable<string> Sentences(string text) =>
        text.Split('\n').SelectMany(p => SentenceBreaks().Split(p)).Select(s => s.Trim()).Where(s => s.Length > 0);

    /// <summary>
    /// Pattern of a mention: the term from the start of a word, with any ending ("Borys" covers "Borysem",
    /// but "łódź" does not cover "łodzi", because the word stem changes), or exactly the whole word.
    /// </summary>
    public Regex MentionPattern(string term, MentionOptions options) => new(
        @"(?<![\p{L}\p{N}])" + Regex.Escape(term.Trim().Normalize(NormalizationForm.FormC)) + (options.HasFlag(MentionOptions.WholeWord) ? @"(?![\p{L}\p{N}])" : ""),
        RegexOptions.CultureInvariant | (options.HasFlag(MentionOptions.CaseSensitive) ? RegexOptions.None : RegexOptions.IgnoreCase));

    [GeneratedRegex(@"[\p{L}\p{M}\p{N}]+(?:[.,'’-][\p{L}\p{M}\p{N}]+)*")]
    private static partial Regex Words();

    [GeneratedRegex(@"(?<=[.!?…][""”’»)]*)\s+(?=[^\p{Ll}\s])")]
    private static partial Regex SentenceBreaks();
}