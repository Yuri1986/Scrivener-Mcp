using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace Scrivener.Core.Rtf;

/// <summary>Dopisuje tekst do RTF Scrivenera, zachowując istniejącą treść bajt w bajt.</summary>
internal static partial class RtfWriter
{
    private const string DefaultHeader =
        "{\\rtf1\\ansi\\ansicpg1252\\uc1\\deff0\n{\\fonttbl{\\f0\\fnil\\fcharset238\\fprq2 Calibri;}}\n" +
        "{\\colortbl;\\red0\\green0\\blue0;\\red255\\green255\\blue255;}\n\\paperw12240\\paperh15840\\margl1800\\margr1800\\margt1440\\margb1440\\f0\\fs24\\cf0\n";

    /// <summary>Akapit do dopisania.</summary>
    public readonly record struct Paragraph(string Text, bool Bold = false);

    /// <summary>
    /// Dopisuje akapity na końcu dokumentu. Gdy dokumentu nie ma, tworzy go z nagłówkiem (czcionki, kolory, strona)
    /// skopiowanym z <paramref name="template"/>.
    /// </summary>
    public static byte[] Append(byte[]? document, byte[]? template, IEnumerable<Paragraph> paragraphs)
    {
        // Latin1 zamienia bajty na znaki jeden do jednego, więc nie zmienia istniejącej treści.
        var existing = document is null ? null : Encoding.Latin1.GetString(document).TrimEnd();
        if (existing is not null && !existing.EndsWith('}'))
        {
            throw new InvalidDataException("RTF nie kończy się zamknięciem grupy.");
        }

        var header = Header(existing) ?? Header(template is null ? null : Encoding.Latin1.GetString(template)) ?? DefaultHeader;
        var size = FontSize().Match(header) is { Success: true } match ? match.Value : "";
        var text = new StringBuilder(existing is null ? header : existing[..^1]);
        var first = existing is null;
        foreach (var paragraph in paragraphs)
        {
            text.Append(first ? "" : "\n\\par").Append("\\pard\\plain \\ltrch\\loch {\\f0").Append(size)
                .Append(paragraph.Bold ? "\\b1" : "\\b0").Append("\\i0 ").Append(Escape(paragraph.Text)).Append('}');
            first = false;
        }

        return Encoding.Latin1.GetBytes(text.Append('}').ToString());
    }

    private static string? Header(string? rtf)
    {
        var end = rtf?.IndexOf("\\pard", StringComparison.Ordinal) ?? -1;
        return end > 0 && rtf!.StartsWith("{\\rtf", StringComparison.Ordinal) && rtf.Contains("{\\f0", StringComparison.Ordinal) ? rtf[..end] : null;
    }

    private static string Escape(string text)
    {
        var result = new StringBuilder();
        foreach (var c in text)
        {
            switch (c)
            {
                case '\\' or '{' or '}':
                    result.Append('\\').Append(c);
                    break;
                case '\t':
                    result.Append("\\tab ");
                    break;
                case < ' ':
                    break;
                case < '\u007F':
                    result.Append(c);
                    break;
                default:
                    result.Append(CultureInfo.InvariantCulture, $"\\u{(int)c}\\'3F");
                    break;
            }
        }

        return result.ToString();
    }

    [GeneratedRegex(@"\\fs\d+(?=[^{}]*\z)")]
    private static partial Regex FontSize();
}
