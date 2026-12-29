using System.Text;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;

using Scrivener.Core.Project.Models;
using Scrivener.Core.Rtf.Services;
using Scrivener.Core.Writing.Models;


namespace Scrivener.Core.Writing.Services;

/// <summary>
/// The <c>Files/search.indexes</c> file. After opening a project, Scrivener takes from it the synopses for the corkboard and the text for
/// searching, so without an update it shows the state from before the server's write (docs/FORMAT.md, 6). This is derived data, never a source of content.
/// </summary>
public sealed partial class SearchIndex
{
    public const string Path = "Files/search.indexes";

    private readonly RtfDocumentReader _rtf;
    private readonly ScrivenerXml _xml;

    public SearchIndex(RtfDocumentReader rtf, ScrivenerXml xml)
    {
        ArgumentNullException.ThrowIfNull(rtf);
        ArgumentNullException.ThrowIfNull(xml);

        _rtf = rtf;
        _xml = xml;
    }

    // The same order of elements as in Scrivener.
    private static readonly string[] Fields = ["Title", "Synopsis", "Text", "CustomMetaData", "Notes", "Comments"];

    /// <summary>
    /// Applies the given file and binder changes to the index and leaves the entries of other documents alone.
    /// Returns <c>null</c> when the index stays as it is, and when it cannot be read: it must not block the writing of the actual data.
    /// </summary>
    /// <param name="current">Current index.</param>
    /// <param name="changes">Changes of project files.</param>
    /// <param name="before">Binder before the change.</param>
    /// <param name="after">Binder after the change.</param>
    /// <param name="read">Reads a file in its state after the change.</param>
    public byte[]? Update(
        byte[] current, IReadOnlyList<FileChange> changes, ScrivxContent before, ScrivxContent after, Func<string, byte[]?> read)
    {
        try
        {
            var xml = _xml.Load(current);
            if (xml.Root?.Name.LocalName != "SearchIndexes" || xml.Root.Element("Documents") is not { } documents)
            {
                return null;
            }

            Update(documents, changes, before, after, read);
            var updated = _xml.ToBytes(xml);
            return updated.AsSpan().SequenceEqual(current) ? null : updated;
        }
        catch (Exception e) when (e is XmlException or InvalidDataException)
        {
            return null;
        }
    }

    private void Update(
        XElement documents, IReadOnlyList<FileChange> changes, ScrivxContent before, ScrivxContent after, Func<string, byte[]?> read)
    {
        var old = before.Items.DistinctBy(i => i.Id).ToDictionary(i => i.Id);
        var changed = changes.Select(c => DataFile().Match(c.Path)).Where(m => m.Success)
            .ToLookup(m => m.Groups["id"].Value, m => m.Groups["file"].Value);
        foreach (var item in after.Items)
        {
            var isNew = !old.Remove(item.Id, out var previous);
            var fields = changed[item.Id].Select(FieldOf).OfType<string>().ToHashSet();
            if (!isNew && !Custom(previous!).Equals(Custom(item), StringComparison.Ordinal))
            {
                fields.Add("CustomMetaData");
            }

            if (isNew || fields.Count > 0)
            {
                Refresh(documents, item, fields, read);
            }
        }

        foreach (var removed in old.Keys)
        {
            Find(documents, removed)?.Remove();
        }
    }

    private void Refresh(XElement documents, BinderItem item, HashSet<string> fields, Func<string, byte[]?> read)
    {
        var document = Find(documents, item.Id);
        if (document is null)
        {
            document = new XElement("Document", new XAttribute("ID", item.Id));
            var next = documents.Elements("Document").FirstOrDefault(d => string.CompareOrdinal((string?)d.Attribute("ID"), item.Id) > 0);
            if (next is null)
            {
                documents.Add(document);
            }
            else
            {
                next.AddBeforeSelf(document);
            }

            // Without an entry there is nothing to complete, so a whole one is created.
            fields = ["Title", "Synopsis", "Text", "CustomMetaData", "Notes"];
        }

        foreach (var field in Fields.Where(fields.Contains))
        {
            var value = Printable(field switch
            {
                "Title" => item.Title,
                "Synopsis" => read(item.DataFile("synopsis.txt")) is { } synopsis ? Encoding.UTF8.GetString(synopsis) : "",
                "Text" => Rtf("content.rtf"),
                "Notes" => Rtf("notes.rtf"),
                _ => Custom(item),
            });
            var element = document.Element(field);
            if (value.Length == 0)
            {
                element?.Remove();
            }
            else if (element is not null)
            {
                element.Value = value;
            }
            else
            {
                var following = Fields.SkipWhile(f => f != field).Skip(1).Select(f => document.Element(f)).OfType<XElement>().FirstOrDefault();
                var added = new XElement(field, value);
                if (following is null)
                {
                    document.Add(added);
                }
                else
                {
                    following.AddBeforeSelf(added);
                }
            }
        }

        string Rtf(string file) => read(item.DataFile(file)) is { } rtf ? _rtf.Read(rtf).PlainText : "";
    }

    private static XElement? Find(XElement documents, string id) =>
        documents.Elements("Document").FirstOrDefault(d => (string?)d.Attribute("ID") == id);

    /// <summary>Raw values of custom fields in the order of field IDs, the way Scrivener writes them.</summary>
    private static string Custom(BinderItem item) =>
        string.Join(' ', item.CustomMetadata.OrderBy(m => m.Key, StringComparer.Ordinal).Select(m => m.Value));

    private static string? FieldOf(string file) => file switch
    {
        "synopsis.txt" => "Synopsis",
        "content.rtf" => "Text",
        "notes.rtf" => "Notes",
        _ => null,
    };

    private static string Printable(string text) => string.Concat(text.Where(c => c >= ' ' || c is '\n' or '\t'));

    [GeneratedRegex("^" + DocumentFile.Root + @"(?<id>[^/]+)/(?<file>[^/]+)\z")]
    private static partial Regex DataFile();
}