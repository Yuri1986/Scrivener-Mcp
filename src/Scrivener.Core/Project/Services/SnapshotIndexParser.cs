using System.Text.RegularExpressions;
using System.Xml.Linq;

using Scrivener.Core.Project.Abstractions;
using Scrivener.Core.Project.Models;

namespace Scrivener.Core.Project.Services;

public sealed partial class SnapshotIndexParser : ISnapshotIndexParser
{
    private readonly IXmlLoader _xml;
    private readonly ICommentsParser _comments;

    public SnapshotIndexParser(IXmlLoader xml, ICommentsParser comments)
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