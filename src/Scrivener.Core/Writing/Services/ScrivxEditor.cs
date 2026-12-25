using System.Globalization;
using System.Xml.Linq;

using Scrivener.Core.Project.Models;
using Scrivener.Core.Writing.Abstractions;


namespace Scrivener.Core.Writing.Services;

/// <summary>
/// Edits <c>.scrivx</c>. Because it is written by <see cref="IScrivenerXml"/>, only the lines concerned by the operation change in the file.
/// </summary>
internal sealed class ScrivxEditor
{
    private static readonly string[] KeywordColors =
    [
        "0.960784 0.729412 0.988235", "0.800000 0.729412 0.988235", "0.709804 0.800000 0.988235", "0.639216 0.890196 0.949020",
        "0.709804 0.949020 0.760784", "0.949020 0.929412 0.690196", "1.000000 0.831373 0.709804", "1.000000 0.760784 0.780392",
    ];

    private readonly IScrivenerXml _format;
    private readonly XDocument _xml;

    public ScrivxEditor(byte[] content, IScrivenerXml format)
    {
        _format = format;
        _xml = format.Load(content);
    }

    private XElement Project => _xml.Root!;

    /// <summary>Date in Scrivener's format: <c>2026-12-22 12:10:58 +0100</c>.</summary>
    public static string FormatDate(DateTimeOffset time) =>
        time.ToString("yyyy-MM-dd HH:mm:ss ", CultureInfo.InvariantCulture)
        + time.ToString("zzz", CultureInfo.InvariantCulture).Replace(":", "", StringComparison.Ordinal);

    /// <summary>Sets an element in <c>MetaData</c>; <c>null</c> removes it. A new one goes to the start, in the order LabelID, StatusID.</summary>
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

    /// <summary>Sets the raw value of a custom field; <c>null</c> removes the entry. Entries are sorted by field ID.</summary>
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

    /// <summary>Adds a keyword definition the way Scrivener does: an ID one higher than the highest, at the start of the list.</summary>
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

    /// <summary>Adds the definition of a custom text field. The ID is the title in lower case, as in fields created in Scrivener.</summary>
    public string AddTextField(string title)
    {
        var settings = Project.Element("CustomMetaDataSettings");
        if (settings is null)
        {
            settings = new XElement("CustomMetaDataSettings");
            InsertBefore(Project, Project.Element("ProjectTargets"), settings);
        }

        var known = settings.Elements("MetaDataField").Select(f => (string?)f.Attribute("ID")).ToHashSet();
        var name = string.Concat(title.Where(char.IsLetterOrDigit)).ToLowerInvariant();
        var id = name;
        for (var i = 2; known.Contains(id); i++)
        {
            id = name + i.ToString(CultureInfo.InvariantCulture);
        }

        settings.Add(new XElement(
            "MetaDataField", new XAttribute("Type", "Text"), new XAttribute("ID", id), new XAttribute("Wraps", "No"), new XAttribute("Align", "Left"),
            new XElement("Title", title)));
        return id;
    }

    /// <summary>
    /// Adds an item at the end of its parent. Without a parent it goes to the top level, before the trash.
    /// It is included in compile, like a new document in Scrivener; outside Draft this has no effect.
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

    /// <summary>Marks the item and the project as modified, like a save in Scrivener.</summary>
    public void Touch(string id, DateTimeOffset time)
    {
        var date = FormatDate(time);
        Item(id).SetAttributeValue("Modified", date);
        Project.SetAttributeValue("Modified", date);
        Project.SetAttributeValue("ModID", Guid.NewGuid().ToString("D").ToUpperInvariant());
    }

    public byte[] ToBytes() => _format.ToBytes(_xml);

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
            // Only indentation is left; without it the element is written as <MetaData/>.
            parent.RemoveNodes();
        }
    }
}