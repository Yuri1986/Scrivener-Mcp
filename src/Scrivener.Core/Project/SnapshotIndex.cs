using System.Text.RegularExpressions;
using System.Xml.Linq;
using Scrivener.Core.Rtf;

namespace Scrivener.Core.Project;

internal sealed record SnapshotEntry(string Stamp, string Title, IReadOnlyDictionary<string, DocumentComment> Comments);

/// <summary>Plik <c>index.xml</c> z katalogu snapshotów dokumentu.</summary>
internal static partial class SnapshotIndex
{
    public static SnapshotEntry[] Parse(byte[] xml)
    {
        var root = ScrivenerProject.LoadXml(xml).Root;
        return root?.Name == "Snapshots"
            ? [.. root.Elements("Snapshot").Select(ParseEntry)]
            : throw new InvalidDataException("Brak elementu Snapshots.");
    }

    private static SnapshotEntry ParseEntry(XElement entry)
    {
        var date = (string?)entry.Element("Date") ?? "";
        // Plik RTF nie jest wskazany w indeksie. Jego nazwa wynika z daty.
        var match = DatePattern().Match(date);
        return match.Success
            ? new SnapshotEntry(
                match.Result("$1-$2-$3-$4$5"),
                ((string?)entry.Element("Title") ?? "").Trim(),
                ScrivenerProject.ParseComments(entry.Element("Comments")))
            : throw new InvalidDataException($"Nieznany format daty snapshotu: „{date}”.");
    }

    [GeneratedRegex(@"^\s*([0-9]{4}-[0-9]{2}-[0-9]{2}) ([0-9]{2}):([0-9]{2}):([0-9]{2}) ([+-][0-9]{4})\s*$")]
    private static partial Regex DatePattern();
}
