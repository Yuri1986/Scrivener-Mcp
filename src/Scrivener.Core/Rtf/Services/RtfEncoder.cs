using System.Globalization;
using System.Text;

using Scrivener.Core.Rtf.Abstractions;

namespace Scrivener.Core.Rtf.Services;

public sealed class RtfEncoder : IRtfEncoder
{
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
