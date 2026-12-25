namespace Scrivener.Tests.Integration.Project.WhenReadingDocument;

public sealed class ShouldChangeNoFile : ProjectTestBase
{
    [Fact]
    public void ForEveryItem()
    {
        var before = Hashes();
        var project = Fixture.Open();
        foreach (var item in project.ItemsWithTrash())
        {
            _ = project.ReadContent(item).ToMarkdown(project.ReadComments(item)) + project.ReadNotes(item).PlainText + project.ReadSynopsis(item);
        }

        Assert.Equal(before, Hashes());

        Dictionary<string, string> Hashes() => Directory.EnumerateFiles(Fixture.DirectoryPath, "*", SearchOption.AllDirectories)
            .ToDictionary(f => f, f => Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(File.ReadAllBytes(f))));
    }
}