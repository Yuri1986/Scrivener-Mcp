using System.Xml.Linq;

namespace Scrivener.Tests.Integration.Project.WhenReadingDocument;

public sealed class ShouldMatchScrivenersOwnIndex : ProjectTestBase
{
    /// <summary>An independent source: the text that Scrivener itself saved in search.indexes.</summary>
    [Fact]
    public void ForContentNotesAndSynopsis()
    {
        var project = Fixture.Open();
        var index = XDocument.Load(Path.Combine(Fixture.DirectoryPath, "Files", "search.indexes"));
        var compared = 0;
        foreach (var entry in index.Descendants("Document"))
        {
            var item = project.Find((string)entry.Attribute("ID")!);
            Assert.Equal(Clean(entry, "Text"), project.ReadContent(item).PlainText);
            Assert.Equal(Clean(entry, "Notes"), project.ReadNotes(item).PlainText);
            Assert.Equal(Clean(entry, "Synopsis"), project.ReadSynopsis(item));
            compared++;
        }

        Assert.True(compared >= 10);

        static string Clean(XElement entry, string name) =>
            string.Join('\n', ((string?)entry.Element(name) ?? "").Split('\n').Select(l => l.TrimEnd())).TrimEnd();
    }
}