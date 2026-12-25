using Scrivener.Tests.Common.IO.Services;
namespace Scrivener.Tests.Integration.Project.WhenReadingDocument;

public sealed class ShouldChangeNoFile : ProjectTestBase
{
    [Test]
    public async Task ForEveryItem()
    {
        var before = FolderState.OfFiles(Fixture.DirectoryPath);
        var project = Fixture.Open();
        foreach (var item in project.ItemsWithTrash())
        {
            _ = project.ReadContent(item).ToMarkdown(project.ReadComments(item)) + project.ReadNotes(item).PlainText + project.ReadSynopsis(item);
        }

        await Assert.That(FolderState.OfFiles(Fixture.DirectoryPath)).IsEquivalentTo(before);
    }
}