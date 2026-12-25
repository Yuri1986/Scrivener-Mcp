using System.Xml;

using Scrivener.Core.Common.Exceptions;
using Scrivener.Core.Writing.Abstractions;

namespace Scrivener.Core.Writing.Services;

public sealed class EditText : IEditText
{
    public string Lines(string text) => text.ReplaceLineEndings("\n");

    public bool Same(string a, string b) => string.Equals(a.Trim(), b.Trim(), StringComparison.OrdinalIgnoreCase);

    public string SingleLine(string value, string name)
    {
        var trimmed = value.Trim();
        return trimmed.AsSpan().IndexOfAny('\r', '\n') < 0
            ? trimmed
            : throw new ScrivenerException($"The value “{name}” must fit on one line.");
    }

    public string Title(string value, string name)
    {
        var title = SingleLine(value, name);
        return title.Length > 0 ? VerifyCharacters(title) : throw new ScrivenerException($"The value “{name}” must not be empty.");
    }

    public string Content(string text)
    {
        var body = Lines(text).Trim('\n');
        return string.IsNullOrWhiteSpace(body) ? throw new ScrivenerException("The page content must not be empty.") : body;
    }

    public List<string> Names(IReadOnlyList<string> keywords)
    {
        List<string> names = [.. keywords.Select(k => SingleLine(k, "keyword")).Where(k => k.Length > 0).Distinct(StringComparer.OrdinalIgnoreCase)];
        return names.Count > 0 ? names : throw new ScrivenerException("Give at least one keyword.");
    }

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