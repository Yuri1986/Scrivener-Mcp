using System.Xml.Linq;

namespace Scrivener.Tests.Integration.Project.WhenReadingSnapshots;

public sealed class ShouldMatchScrivenersOwnIndex : ProjectTestBase
{
    /// <summary>An independent source: the text that Scrivener itself saved in snapshot.indexes.</summary>
    [Fact]
    public void ForTextAndComments()
    {
        var project = Fixture.Open();
        var compared = 0;
        foreach (var id in project.SnapshotDocumentIds())
        {
            var index = XDocument.Load(Path.Combine(SnapshotFolder(id), "snapshot.indexes")).Descendants("Snapshot").ToList();
            foreach (var (snapshot, entry) in project.Snapshots(id).Zip(index))
            {
                var expected = string.Join('\n', ((string)entry.Element("Text")!).ReplaceLineEndings("\n").Split('\n').Select(l => l.TrimEnd())).TrimEnd();
                Assert.Equal(expected, project.ReadSnapshot(snapshot).PlainText);
                Assert.Equal(((string?)entry.Element("Comments") ?? "").Trim(), string.Join('\n', project.ReadSnapshotComments(snapshot).Values.Select(c => c.Text)));
                compared++;
            }
        }

        Assert.Equal(3, compared);
    }
}