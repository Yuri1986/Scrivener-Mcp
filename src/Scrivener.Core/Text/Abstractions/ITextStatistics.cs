using System.Text.RegularExpressions;

using Scrivener.Core.Text.Models;

namespace Scrivener.Core.Text.Abstractions;

/// <summary>Words, sentences and mentions in plain text.</summary>
public interface ITextStatistics
{
    /// <summary>Counts words like the bar under Scrivener's editor (docs/FORMAT.md, 7).</summary>
    int CountWords(string text);

    IEnumerable<string> Sentences(string text);

    /// <summary>
    /// Pattern of a mention: the term from the start of a word, with any ending ("Borys" covers "Borysem",
    /// but "łódź" does not cover "łodzi", because the word stem changes), or exactly the whole word.
    /// </summary>
    Regex MentionPattern(string term, MentionOptions options);
}