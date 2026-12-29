using System.Globalization;
using System.Text;
using System.Xml;
using System.Xml.Linq;

using Scrivener.Core.Writing.Abstractions;

namespace Scrivener.Core.Writing.Services;

/// <summary>XML laid out like Scrivener's: 4 spaces, LF, no BOM, <c>&amp;quot;</c> in text. Reading and writing without changes gives the same bytes.</summary>
public sealed class ScrivenerXml : IScrivenerXml
{
    public XDocument Load(byte[] content)
    {
        using var stream = new MemoryStream(content);
        using var reader = XmlReader.Create(stream, new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null });
        return XDocument.Load(reader, LoadOptions.PreserveWhitespace);
    }

    public byte[] ToBytes(XDocument xml)
    {
        var text = new StringBuilder("<?xml version=\"1.0\" encoding=\"UTF-8\"?>\n");
        Write(text, xml.Root!, 0);
        return Encoding.UTF8.GetBytes(text.Append('\n').ToString());
    }

    public string FormatDate(DateTimeOffset time) =>
        time.ToString("yyyy-MM-dd HH:mm:ss ", CultureInfo.InvariantCulture)
        + time.ToString("zzz", CultureInfo.InvariantCulture).Replace(":", "", StringComparison.Ordinal);

    private static void Write(StringBuilder text, XElement element, int depth)
    {
        text.Append('<').Append(element.Name.LocalName);
        foreach (var attribute in element.Attributes())
        {
            text.Append(' ').Append(attribute.Name.LocalName).Append("=\"").Append(Escape(attribute.Value)
                .Replace("\n", "&#xA;", StringComparison.Ordinal).Replace("\t", "&#x9;", StringComparison.Ordinal)).Append('"');
        }

        if (element.IsEmpty)
        {
            text.Append("/>");
            return;
        }

        text.Append('>');
        // White space between elements is only indentation. In an element with text alone it is content.
        var indented = element.HasElements && element.Nodes().OfType<XText>().All(t => string.IsNullOrWhiteSpace(t.Value));
        foreach (var node in element.Nodes().Where(n => !indented || n is not XText))
        {
            if (indented)
            {
                NewLine(depth + 1);
            }

            switch (node)
            {
                case XElement child:
                    Write(text, child, depth + 1);
                    break;
                case XCData data:
                    text.Append(data);
                    break;
                case XText value:
                    text.Append(Escape(value.Value));
                    break;
                default:
                    text.Append(node);
                    break;
            }
        }

        if (indented)
        {
            NewLine(depth);
        }

        text.Append("</").Append(element.Name.LocalName).Append('>');

        void NewLine(int level) => text.Append('\n').Append(' ', level * 4);
    }

    private static string Escape(string value) => value
        .Replace("&", "&amp;", StringComparison.Ordinal).Replace("<", "&lt;", StringComparison.Ordinal)
        .Replace(">", "&gt;", StringComparison.Ordinal).Replace("\"", "&quot;", StringComparison.Ordinal)
        .Replace("\r", "&#xD;", StringComparison.Ordinal);
}