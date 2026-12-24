using System.Xml;
using System.Xml.Linq;
using Scrivener.Core.Model;

namespace Scrivener.Core.Project;

/// <summary>The content of a <c>.scrivx</c> file that the server needs.</summary>
internal sealed record ScrivxContent(string Identifier, IReadOnlyList<BinderItem> Roots, ProjectDefinitions Definitions)
{
    public IEnumerable<BinderItem> Items => Roots.SelectMany(r => r.SelfAndDescendants());
}

/// <summary>Parser of the <c>.scrivx</c> file (docs/FORMAT.md, 2).</summary>
internal static class ScrivxParser
{
    public static ScrivxContent Parse(byte[] xml)
    {
        using var stream = new MemoryStream(xml);
        using var reader = XmlReader.Create(stream, new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null });
        var root = XDocument.Load(reader).Root;
        if (root?.Name != "ScrivenerProject" || root.Element("Binder") is not { } binder)
        {
            throw new ScrivenerException("The .scrivx file has no ScrivenerProject/Binder element. Is this really a Scrivener 3 project?");
        }

        return new ScrivxContent(
            (string?)root.Attribute("Identifier") ?? "", [.. binder.Elements("BinderItem").Select(ParseItem)], ParseDefinitions(root));
    }

    private static BinderItem ParseItem(XElement element)
    {
        var metadata = element.Element("MetaData");
        var custom = new Dictionary<string, string>();
        foreach (var entry in metadata?.Element("CustomMetaData")?.Elements("MetaDataItem") ?? [])
        {
            if ((string?)entry.Element("FieldID") is { } id)
            {
                custom[id] = (string?)entry.Element("Value") ?? "";
            }
        }

        var item = new BinderItem
        {
            Id = (string?)element.Attribute("UUID") ?? "",
            Type = (string?)element.Attribute("Type") ?? "",
            Title = ((string?)element.Element("Title") ?? "").Trim(),
            Created = (string?)element.Attribute("Created"),
            Modified = (string?)element.Attribute("Modified"),
            IncludeInCompile = (string?)metadata?.Element("IncludeInCompile") == "Yes",
            LabelId = (string?)metadata?.Element("LabelID"),
            StatusId = (string?)metadata?.Element("StatusID"),
            KeywordIds = [.. element.Element("Keywords")?.Elements("KeywordID").Select(k => k.Value) ?? []],
            CustomMetadata = custom,
        };

        foreach (var child in element.Element("Children")?.Elements("BinderItem") ?? [])
        {
            item.Add(ParseItem(child));
        }

        return item;
    }

    private static ProjectDefinitions ParseDefinitions(XElement root) => new(
        Labels: Named(root.Element("LabelSettings")?.Element("Labels")?.Elements("Label")),
        Statuses: Named(root.Element("StatusSettings")?.Element("StatusItems")?.Elements("Status")),
        // Descendants: keywords can be nested (not verified in Phase 0).
        Keywords: [.. (root.Element("Keywords")?.Descendants("Keyword") ?? [])
            .Select(k => new NamedDefinition(Id(k), ((string?)k.Element("Title") ?? "").Trim()))],
        CustomFields: [.. (root.Element("CustomMetaDataSettings")?.Elements("MetaDataField") ?? [])
            .Select(f => new CustomFieldDefinition(
                Id(f),
                ((string?)f.Element("Title") ?? "").Trim(),
                (string?)f.Attribute("Type") ?? "",
                Named(f.Element("ListOptions")?.Elements("Option"))))]);

    private static NamedDefinition[] Named(IEnumerable<XElement>? elements) =>
        [.. (elements ?? []).Select(e => new NamedDefinition(Id(e), e.Value.Trim()))];

    private static string Id(XElement element) => (string?)element.Attribute("ID") ?? "";
}
