namespace Scrivener.Tests.Integration.Storage.WhenReadingWiki;

public sealed class ForFixtureWikis : WikiReadingTestBase
{
    [Theory]
    [InlineData("markdown", 6)]
    [InlineData("wikilinks", 4)]
    public void RoundTripsArticlesByteForByte(string dialect, int count)
    {
        var store = Store(dialect);
        var paths = store.List();

        Assert.Equal(count, paths.Count);
        Assert.All(paths, p => Assert.Equal(File.ReadAllBytes(Path.Combine(Folder(dialect), p)), store.Read(p).ToBytes()));
    }

    [Fact]
    public void SkipsToolFoldersAndOtherFiles() => Assert.Equal(
        ["Broken.md", "Empty.md", "Horizontal rules.md", "Miejsca/Gród Żmijowy.md", "Postacie/Ala.md", "Postacie/Borys.md"],
        Store("markdown").List());
}