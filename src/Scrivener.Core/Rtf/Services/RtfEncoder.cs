using System.Globalization;
using System.Text;


namespace Scrivener.Core.Rtf.Services;

/// <summary>Writes text as RTF source. Every writer of RTF asks here, so that they all escape the same way.</summary>
public sealed class RtfEncoder
{
    /// <summary>The RTF source of a text within one paragraph.</summary>
    /// <param name="text">Text. A tab becomes <c>\tab</c>; other control characters, line feeds included, are left out.</param>
    /// <param name="unicodeSkip">How many characters a reader skips after <c>\u</c>: the <c>\uc</c> value in force at that place.</param>
    public string Encode(string text, int unicodeSkip)
    {
        ArgumentNullException.ThrowIfNull(text);

        // A reader that does not know \u shows what follows it instead: a question mark for each character it would skip.
        var fallback = unicodeSkip == 0 ? " " : string.Concat(Enumerable.Repeat("\\'3F", unicodeSkip));
        var code = new StringBuilder();
        foreach (var c in text)
        {
            switch (c)
            {
                case '\\' or '{' or '}':
                    code.Append('\\').Append(c);
                    break;
                case '\t':
                    code.Append("\\tab ");
                    break;
                case < ' ':
                    break;
                case < '\u007F':
                    code.Append(c);
                    break;
                default:
                    code.Append(CultureInfo.InvariantCulture, $"\\u{(int)c}{fallback}");
                    break;
            }
        }

        return code.ToString();
    }
}