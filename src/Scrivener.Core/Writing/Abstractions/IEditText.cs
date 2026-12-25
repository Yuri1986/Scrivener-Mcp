namespace Scrivener.Core.Writing.Abstractions;

/// <summary>Checks and normalizes the text an edit receives from the author's side.</summary>
public interface IEditText
{
    /// <summary>The text with <c>\n</c> line endings.</summary>
    string Lines(string text);

    /// <summary>Whether two names are the same: without regard to case and surrounding spaces.</summary>
    bool Same(string a, string b);

    /// <summary>The trimmed value. A value of several lines is refused.</summary>
    string SingleLine(string value, string name);

    /// <summary>A title of one line. An empty one is refused.</summary>
    string Title(string value, string name);

    /// <summary>The content of a page. An empty one is refused.</summary>
    string Content(string text);

    /// <summary>Distinct keyword names. An empty list is refused.</summary>
    List<string> Names(IReadOnlyList<string> keywords);

    /// <summary>The same text. Control characters that XML forbids are refused.</summary>
    string VerifyCharacters(string text);
}