using System.Text.RegularExpressions;
using System.Xml.Linq;
using Scrivener.Core.Rtf;

namespace Scrivener.Core.Project;

internal sealed record SnapshotEntry(string Stamp, string Title, IReadOnlyDictionary<string, DocumentComment> Comments);

/// <summary>The <c>index.xml</c> file from a document's snapshot directory.</summary>
internal static partial class SnapshotIndex
{
    public static SnapshotEntry[] Parse(byte[] xml)
    {
        var root = ScrivenerProject.LoadXml(xml).Root;
        return root?.Name == "Snapshots"
            ? [.. root.Elements("Snapshot").Select(ParseEntry)]
            : throw new InvalidDataException("The Snapshots element is missing.");
    }

    private static SnapshotEntry ParseEntry(XElement entry)
    {
        var date = (string?)entry.Element("Date") ?? "";
        // The index does not name the RTF file. Its name follows from the date.
        var match = DatePattern().Match(date);
        return match.Success
            ? new SnapshotEntry(
                match.Result("$1-$2-$3-$4$5"),
                ((string?)entry.Element("Title") ?? "").Trim(),
                ScrivenerProject.ParseComments(entry.Element("Comments")))
            : throw new InvalidDataException($"Unknown snapshot date format: “{date}”.");
    }

    [GeneratedRegex(@"^\s*([0-9]{4}-[0-9]{2}-[0-9]{2}) ([0-9]{2}):([0-9]{2}):([0-9]{2}) ([+-][0-9]{4})\s*$")]
    private static partial Regex DatePattern();
}
