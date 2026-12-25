using System.Xml.Linq;

namespace Scrivener.Tests.Integration.Project.WhenReadingDocument;

public sealed class ShouldMatchScrivenersOwnIndex : ProjectTestBase
{
    /// <summary>An independent source: the text that Scrivener itself saved in search.indexes.</summary>
    [Test]
    public async Task ForContentNotesAndSynopsis()
    {
        var project = Fixture.Open();
        var index = XDocument.Load(Path.Combine(Fixture.DirectoryPath, "Files", "search.indexes"));
        var compared = 0;
        foreach (var entry in index.Descendants("Document"))
        {
            var item = project.Find((string)entry.Attribute("ID")!);
            await Assert.That(project.ReadContent(item).PlainText).IsEqualTo(Clean(entry, "Text"));
            await Assert.That(project.ReadNotes(item).PlainText).IsEqualTo(Clean(entry, "Notes"));
            await Assert.That(project.ReadSynopsis(item)).IsEqualTo(Clean(entry, "Synopsis"));
            compared++;
        }

        await Assert.That(compared >= 10).IsTrue();

        static string Clean(XElement entry, string name) =>
            string.Join('\n', ((string?)entry.Element(name) ?? "").Split('\n').Select(l => l.TrimEnd())).TrimEnd();
    }
}