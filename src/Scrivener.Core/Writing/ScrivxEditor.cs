using System.Globalization;
using System.Text;
using System.Xml;
using System.Xml.Linq;
using Scrivener.Core.Model;

namespace Scrivener.Core.Writing;

/// <summary>
/// Edycja <c>.scrivx</c> z zapisem w układzie Scrivenera: 4 spacje, LF, bez BOM, <c>&amp;quot;</c> w tekście.
/// Dzięki temu w pliku zmieniają się tylko wiersze, których dotyczy operacja.
/// </summary>
internal sealed class ScrivxEditor
{
    private static readonly string[] KeywordColors =
    [
        "0.960784 0.729412 0.988235", "0.800000 0.729412 0.988235", "0.709804 0.800000 0.988235", "0.639216 0.890196 0.949020",
        "0.709804 0.949020 0.760784", "0.949020 0.929412 0.690196", "1.000000 0.831373 0.709804", "1.000000 0.760784 0.780392",
    ];

    private readonly XDocument xml;

    public ScrivxEditor(byte[] content)
    {
        using var stream = new MemoryStream(content);
        using var reader = XmlReader.Create(stream, new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null });
        xml = XDocument.Load(reader, LoadOptions.PreserveWhitespace);
    }

    private XElement Project => xml.Root!;

    /// <summary>Data w formacie Scrivenera: <c>2026-12-22 12:10:58 +0100</c>.</summary>
    public static string FormatDate(DateTimeOffset time) =>
        time.ToString("yyyy-MM-dd HH:mm:ss ", CultureInfo.InvariantCulture)
        + time.ToString("zzz", CultureInfo.InvariantCulture).Replace(":", "", StringComparison.Ordinal);

    /// <summary>Ustawia element w <c>MetaData</c>; <c>null</c> go usuwa. Nowy trafia na początek, w kolejności LabelID, StatusID.</summary>
    public void SetMetadata(string id, string name, string? value)
    {
        var metadata = Metadata(id);
        var element = metadata.Element(name);
        if (value is null)
        {
            Remove(element);
        }
        else if (element is not null)
        {
            element.Value = value;
        }
        else if (name == "StatusID" && metadata.Element("LabelID") is { } label)
        {
            label.AddAfterSelf(new XElement(name, value));
        }
        else
        {
            metadata.AddFirst(new XElement(name, value));
        }
    }

    /// <summary>Ustawia surową wartość pola własnego; <c>null</c> usuwa wpis. Wpisy są posortowane po ID pola.</summary>
    public void SetCustomMetadata(string id, string fieldId, string? value)
    {
        var metadata = Metadata(id);
        var custom = metadata.Element("CustomMetaData");
        var entry = custom?.Elements("MetaDataItem").FirstOrDefault(e => (string?)e.Element("FieldID") == fieldId);
        if (value is null)
        {
            Remove(entry);
            if (custom is { HasElements: false })
            {
                Remove(custom);
            }

            return;
        }

        if (entry is not null)
        {
            entry.SetElementValue("Value", value);
            return;
        }

        if (custom is null)
        {
            metadata.Add(custom = new XElement("CustomMetaData"));
        }

        var added = new XElement("MetaDataItem", new XElement("FieldID", fieldId), new XElement("Value", value));
        InsertBefore(custom, custom.Elements().FirstOrDefault(e => string.CompareOrdinal((string?)e.Element("FieldID"), fieldId) > 0), added);
    }

    public void SetKeywords(string id, IReadOnlyList<string> keywordIds)
    {
        var item = Item(id);
        var keywords = item.Element("Keywords");
        if (keywordIds.Count == 0)
        {
            Remove(keywords);
            return;
        }

        if (keywords is null)
        {
            keywords = new XElement("Keywords");
            InsertBefore(item, item.Elements().FirstOrDefault(e => e.Name.LocalName is "Bookmarks" or "Children"), keywords);
        }

        keywords.ReplaceNodes(keywordIds.Select(k => new XElement("KeywordID", k)));
    }

    /// <summary>Dodaje definicję keywordu tak jak Scrivener: ID większe o 1 od największego, na początku listy.</summary>
    public string AddKeywordDefinition(string title)
    {
        var definitions = Project.Element("Keywords");
        if (definitions is null)
        {
            definitions = new XElement("Keywords");
            InsertBefore(Project, Project.Element("SectionTypes"), definitions);
        }

        var number = definitions.Descendants("Keyword")
            .Select(k => int.TryParse((string?)k.Attribute("ID"), CultureInfo.InvariantCulture, out var id) ? id : 0).DefaultIfEmpty().Max() + 1;
        var added = number.ToString(CultureInfo.InvariantCulture);
        definitions.AddFirst(new XElement(
            "Keyword", new XAttribute("ID", added), new XElement("Title", title), new XElement("Color", KeywordColors[(number - 1) % KeywordColors.Length])));
        return added;
    }

    /// <summary>
    /// Dodaje element na końcu rodzica. Bez rodzica trafia na najwyższy poziom, przed kosz.
    /// Udział w kompilacji jest włączony, jak w nowym dokumencie Scrivenera; poza Draft nie ma to skutku.
    /// </summary>
    public void AddItem(string? parentId, string id, string type, string title, DateTimeOffset time)
    {
        var date = FormatDate(time);
        var added = new XElement(
            "BinderItem", new XAttribute("UUID", id), new XAttribute("Type", type), new XAttribute("Created", date), new XAttribute("Modified", date),
            new XElement("Title", title), new XElement("MetaData", new XElement("IncludeInCompile", "Yes")));
        if (parentId is null)
        {
            var binder = Project.Element("Binder")!;
            InsertBefore(binder, binder.Elements("BinderItem").FirstOrDefault(i => (string?)i.Attribute("Type") == BinderItemTypes.Trash), added);
            return;
        }

        var parent = Item(parentId);
        var children = parent.Element("Children");
        if (children is null)
        {
            parent.Add(children = new XElement("Children"));
        }

        children.Add(added);
    }

    /// <summary>Oznacza element i projekt jako zmienione, jak przy zapisie w Scrivenerze.</summary>
    public void Touch(string id, DateTimeOffset time)
    {
        var date = FormatDate(time);
        Item(id).SetAttributeValue("Modified", date);
        Project.SetAttributeValue("Modified", date);
        Project.SetAttributeValue("ModID", Guid.NewGuid().ToString("D").ToUpperInvariant());
    }

    public byte[] ToBytes()
    {
        var text = new StringBuilder("<?xml version=\"1.0\" encoding=\"UTF-8\"?>\n");
        Write(text, Project, 0);
        return Encoding.UTF8.GetBytes(text.Append('\n').ToString());
    }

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
        // Białe znaki między elementami to tylko wcięcia. W elemencie z samym tekstem są treścią.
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

    private XElement Item(string id) => Project.Element("Binder")!.Descendants("BinderItem").Single(i => (string?)i.Attribute("UUID") == id);

    private XElement Metadata(string id)
    {
        var item = Item(id);
        var metadata = item.Element("MetaData");
        if (metadata is null)
        {
            metadata = new XElement("MetaData");
            item.Element("Title")!.AddAfterSelf(metadata);
        }

        return metadata;
    }

    private static void InsertBefore(XElement parent, XElement? next, XElement added)
    {
        if (next is null)
        {
            parent.Add(added);
        }
        else
        {
            next.AddBeforeSelf(added);
        }
    }

    private static void Remove(XElement? element)
    {
        var parent = element?.Parent;
        element?.Remove();
        if (parent is { HasElements: false })
        {
            // Zostały same wcięcia; bez nich element zapisze się jako <MetaData/>.
            parent.RemoveNodes();
        }
    }
}
