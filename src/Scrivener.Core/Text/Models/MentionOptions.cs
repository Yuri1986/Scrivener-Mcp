namespace Scrivener.Core.Text.Models;

/// <summary>How a mention of a term is matched.</summary>
[Flags]
public enum MentionOptions
{
    /// <summary>The term from the start of a word, with any ending, ignoring case.</summary>
    None = 0,

    /// <summary>Exactly the whole word.</summary>
    WholeWord = 1,

    /// <summary>Upper and lower case must match.</summary>
    CaseSensitive = 2,
}