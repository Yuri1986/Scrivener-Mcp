using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;

namespace Scrivener.Core.Rtf;

/// <summary>
/// A project style from <c>Files/styles.xml</c> with what is needed to write a paragraph: the paragraph's RTF codes and the font size
/// in half-points (<c>null</c> when the style does not change the font). <c>Font</c> is the typeface, if the style sets one.
/// </summary>
public sealed record TextStyle(string Id, string Name, string ParagraphCodes, int? FontSize, bool Bold, bool Italic, int HeadingLevel, string? Font);

/// <summary>Meaning of a style that has a counterpart in Markdown.</summary>
public enum StyleRole
{
    Other,
    Quote,
    Code,
    CodeSpan,
}

/// <summary>Project styles. The default styles have English names in localized Scrivener too (docs/FORMAT.md, 3.2).</summary>
public sealed partial class StyleSheet
{
    private const string BlockQuoteName = "Block Quote";
    private const string CodeBlockName = "Code Block";
    private const string CodeSpanName = "Code Span";

    private readonly Dictionary<string, TextStyle> styles;

    private StyleSheet(Dictionary<string, TextStyle> styles) => this.styles = styles;

    public static StyleSheet Empty { get; } = new([]);

    public TextStyle? BlockQuote => styles.Values.FirstOrDefault(s => s.Name == BlockQuoteName);

    public TextStyle? CodeBlock => styles.Values.FirstOrDefault(s => s.Name == CodeBlockName);

    /// <summary>Character style; its paragraph codes do not matter.</summary>
    public TextStyle? CodeSpan => styles.Values.FirstOrDefault(s => s.Name == CodeSpanName);

    public TextStyle? Heading(int level) => styles.Values.FirstOrDefault(s => s.HeadingLevel == level);

    /// <summary>Meaning of the document's styles by their numbers in <c>content.styles</c>.</summary>
    public Func<int, StyleRole> Resolver(IReadOnlyList<string> ids) => n =>
        n >= ids.Count ? StyleRole.Other : styles.GetValueOrDefault(ids[n])?.Name switch
        {
            BlockQuoteName => StyleRole.Quote,
            CodeBlockName => StyleRole.Code,
            CodeSpanName => StyleRole.CodeSpan,
            _ => StyleRole.Other,
        };

    /// <summary>Styles written in a way the server does not understand are skipped.</summary>
    public static StyleSheet Parse(byte[] xml)
    {
        using var stream = new MemoryStream(xml);
        using var reader = XmlReader.Create(stream, new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null });
        var result = new Dictionary<string, TextStyle>(StringComparer.OrdinalIgnoreCase);
        foreach (var style in XDocument.Load(reader).Root?.Elements("Style") ?? [])
        {
            var id = (string?)style.Attribute("ID");
            var format = Format().Match((string?)style.Element("Format") ?? "");
            if (id is null || !format.Success || (string?)style.Attribute("Type") is not ("Para" or "Para+Char" or "Char"))
            {
                continue;
            }

            var hasFont = (string?)style.Attribute("Type") != "Para";
            result[id] = new TextStyle(
                id, (string?)style.Attribute("Name") ?? "", format.Groups["paragraph"].Value,
                hasFont ? int.Parse(format.Groups["size"].ValueSpan, CultureInfo.InvariantCulture) : null,
                hasFont && format.Groups["bold"].Value == "1", hasFont && format.Groups["italic"].Value == "1",
                format.Groups["level"].Success ? int.Parse(format.Groups["level"].ValueSpan, CultureInfo.InvariantCulture) : 0,
                hasFont && ((string?)style.Attribute("FontChange") ?? "").Contains("Face", StringComparison.Ordinal)
                    && FontName().Match((string?)style.Element("Format") ?? "") is { Success: true } font ? font.Groups["name"].Value : null);
        }

        return new StyleSheet(result);
    }

    /// <summary>List of the document's style UUIDs from <c>content.styles</c>.</summary>
    internal static string[] ParseIds(byte[] content) =>
        Encoding.UTF8.GetString(content).Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);

    [GeneratedRegex(@"\\pard\\plain (?<paragraph>(?:\\[a-z]+-?\d*)*?)\\ltrch\\loch \{\\f\d+\\fs(?<size>\d+)\\b(?<bold>[01])\\i(?<italic>[01]) (?:<\$Scr_H::(?<level>[1-6])>)?")]
    private static partial Regex Format();

    [GeneratedRegex(@"\{\\f0(?:\\[a-z]+\d*)* (?<name>[\w -]+);\}")]
    private static partial Regex FontName();
}
