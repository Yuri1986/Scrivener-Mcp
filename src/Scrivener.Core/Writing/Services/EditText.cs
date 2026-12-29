using System.Xml;

using Scrivener.Core.Common.Exceptions;

namespace Scrivener.Core.Writing.Services;

/// <summary>Checks and normalizes the text an edit receives from the author's side.</summary>
public sealed class EditText
{
    /// <summary>The text with <c>\n</c> line endings.</summary>
    public string Lines(string text) => text.ReplaceLineEndings("\n");

    /// <summary>The trimmed value. A value of several lines is refused.</summary>
    public string SingleLine(string value, string name)
    {
        var trimmed = value.Trim();
        return trimmed.AsSpan().IndexOfAny('\r', '\n') < 0
            ? trimmed
            : throw new ScrivenerException($"The value “{name}” must fit on one line.");
    }

    /// <summary>A title of one line. An empty one is refused.</summary>
    public string Title(string value, string name)
    {
        var title = SingleLine(value, name);
        return title.Length > 0 ? VerifyCharacters(title) : throw new ScrivenerException($"The value “{name}” must not be empty.");
    }

    /// <summary>The content of a page. An empty one is refused.</summary>
    public string Content(string text)
    {
        var body = Lines(text).Trim('\n');
        return string.IsNullOrWhiteSpace(body) ? throw new ScrivenerException("The page content must not be empty.") : body;
    }

    /// <summary>Distinct keyword names. An empty list is refused.</summary>
    public List<string> Names(IReadOnlyList<string> keywords)
    {
        List<string> names = [.. keywords.Select(k => SingleLine(k, "keyword")).Where(k => k.Length > 0).Distinct(StringComparer.OrdinalIgnoreCase)];
        return names.Count > 0 ? names : throw new ScrivenerException("Give at least one keyword.");
    }

    /// <summary>The same text. Control characters that XML forbids are refused.</summary>
    public string VerifyCharacters(string text)
    {
        try
        {
            return XmlConvert.VerifyXmlChars(text);
        }
        catch (XmlException e)
        {
            throw new ScrivenerException("The text contains forbidden control characters.", e);
        }
    }
}