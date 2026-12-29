using System.Text.RegularExpressions;
using System.Xml.Linq;

using Scrivener.Core.Project.Models;

namespace Scrivener.Core.Project.Services;

/// <summary>Parser of the <c>index.xml</c> file from a document's snapshot directory.</summary>
public sealed partial class SnapshotIndexParser
{
    private readonly XmlLoader _xml;
    private readonly CommentsParser _comments;

    public SnapshotIndexParser(XmlLoader xml, CommentsParser comments)
    {
        ArgumentNullException.ThrowIfNull(xml);
        ArgumentNullException.ThrowIfNull(comments);

        _xml = xml;
        _comments = comments;
    }

    public SnapshotEntry[] Parse(byte[] xml)
    {
        var root = _xml.Load(xml).Root;
        return root?.Name == "Snapshots"
            ? [.. root.Elements("Snapshot").Select(ParseEntry)]
            : throw new InvalidDataException("The Snapshots element is missing.");
    }

    private SnapshotEntry ParseEntry(XElement entry)
    {
        var date = (string?)entry.Element("Date") ?? "";
        // The index does not name the RTF file. Its name follows from the date.
        var match = DatePattern().Match(date);
        return match.Success
            ? new SnapshotEntry(
                match.Result("$1-$2-$3-$4$5"),
                ((string?)entry.Element("Title") ?? "").Trim(),
                _comments.Parse(entry.Element("Comments")))
            : throw new InvalidDataException($"Unknown snapshot date format: “{date}”.");
    }

    [GeneratedRegex(@"^\s*([0-9]{4}-[0-9]{2}-[0-9]{2}) ([0-9]{2}):([0-9]{2}):([0-9]{2}) ([+-][0-9]{4})\s*$")]
    private static partial Regex DatePattern();
}