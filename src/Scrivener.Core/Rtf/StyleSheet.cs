using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;

namespace Scrivener.Core.Rtf;

/// <summary>
/// Styl projektu z <c>Files/styles.xml</c> z tym, co jest potrzebne do zapisania akapitu: kody RTF akapitu
/// i rozmiar czcionki w półpunktach (<c>null</c>, gdy styl nie zmienia czcionki).
/// </summary>
public sealed record TextStyle(string Id, string Name, string ParagraphCodes, int? FontSize, bool Bold, bool Italic, int HeadingLevel);

/// <summary>Style projektu. Nazwy domyślnych stylów są angielskie także w polskim Scrivenerze (docs/FORMAT.md, 3.2).</summary>
public sealed partial class StyleSheet
{
    private const string BlockQuoteName = "Block Quote";

    private readonly Dictionary<string, TextStyle> styles;

    private StyleSheet(Dictionary<string, TextStyle> styles) => this.styles = styles;

    public static StyleSheet Empty { get; } = new([]);

    public TextStyle? BlockQuote => styles.Values.FirstOrDefault(s => s.Name == BlockQuoteName);

    public TextStyle? Heading(int level) => styles.Values.FirstOrDefault(s => s.HeadingLevel == level);

    public bool IsBlockQuote(string id) => styles.GetValueOrDefault(id)?.Name == BlockQuoteName;

    /// <summary>Styl, którego zapisu serwer nie rozumie, jest pomijany.</summary>
    public static StyleSheet Parse(byte[] xml)
    {
        using var stream = new MemoryStream(xml);
        using var reader = XmlReader.Create(stream, new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null });
        var result = new Dictionary<string, TextStyle>(StringComparer.OrdinalIgnoreCase);
        foreach (var style in XDocument.Load(reader).Root?.Elements("Style") ?? [])
        {
            var id = (string?)style.Attribute("ID");
            var format = Format().Match((string?)style.Element("Format") ?? "");
            if (id is null || !format.Success || (string?)style.Attribute("Type") is not ("Para" or "Para+Char"))
            {
                continue;
            }

            var hasFont = (string?)style.Attribute("Type") == "Para+Char";
            result[id] = new TextStyle(
                id, (string?)style.Attribute("Name") ?? "", format.Groups["paragraph"].Value,
                hasFont ? int.Parse(format.Groups["size"].ValueSpan, CultureInfo.InvariantCulture) : null,
                hasFont && format.Groups["bold"].Value == "1", hasFont && format.Groups["italic"].Value == "1",
                format.Groups["level"].Success ? int.Parse(format.Groups["level"].ValueSpan, CultureInfo.InvariantCulture) : 0);
        }

        return new StyleSheet(result);
    }

    /// <summary>Lista UUID-ów stylów dokumentu z <c>content.styles</c>.</summary>
    internal static string[] ParseIds(byte[] content) =>
        Encoding.UTF8.GetString(content).Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);

    [GeneratedRegex(@"\\pard\\plain (?<paragraph>(?:\\[a-z]+-?\d*)*?)\\ltrch\\loch \{\\f\d+\\fs(?<size>\d+)\\b(?<bold>[01])\\i(?<italic>[01]) (?:<\$Scr_H::(?<level>[1-6])>)?")]
    private static partial Regex Format();
}
