using System.Xml.Linq;

namespace Scrivener.Tests.Integration.Project.WhenReadingSnapshots;

public sealed class ShouldMatchScrivenersOwnIndex : ProjectTestBase
{
    /// <summary>An independent source: the text that Scrivener itself saved in snapshot.indexes.</summary>
    [Test]
    public async Task ForTextAndComments()
    {
        var project = Fixture.Open();
        var compared = 0;
        foreach (var id in project.Snapshots.DocumentIds())
        {
            var index = XDocument.Load(Path.Combine(SnapshotFolder(id), "snapshot.indexes")).Descendants("Snapshot").ToList();
            foreach (var (snapshot, entry) in project.Snapshots.Of(id).Zip(index))
            {
                var expected = string.Join('\n', ((string)entry.Element("Text")!).ReplaceLineEndings("\n").Split('\n').Select(l => l.TrimEnd())).TrimEnd();
                await Assert.That(project.Snapshots.Read(snapshot).PlainText).IsEqualTo(expected);
                await Assert.That(string.Join('\n', project.Snapshots.ReadComments(snapshot).Values.Select(c => c.Text))).IsEqualTo(((string?)entry.Element("Comments") ?? "").Trim());
                compared++;
            }
        }

        await Assert.That(compared).IsEqualTo(3);
    }
}