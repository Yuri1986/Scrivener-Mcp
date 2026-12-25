using TUnit.Assertions.Enums;
namespace Scrivener.Tests.Integration.Storage.WhenReadingWiki;

public sealed class ForFixtureWikis : WikiReadingTestBase
{
    [Test]
    [Arguments("markdown", 6)]
    [Arguments("wikilinks", 4)]
    public async Task RoundTripsArticlesByteForByte(string dialect, int count)
    {
        var store = Store(dialect);
        var paths = store.List();

        await Assert.That(paths.Count).IsEqualTo(count);
        foreach (var p in paths)
        {
            await Assert.That(store.Read(p).ToBytes()).IsEquivalentTo(File.ReadAllBytes(Path.Combine(Folder(dialect), p)), CollectionOrdering.Matching);
        }
    }

    [Test]
    public async Task SkipsToolFoldersAndOtherFiles() => await Assert.That(Store("markdown").List()).IsEquivalentTo(["Broken.md", "Empty.md", "Horizontal rules.md", "Miejsca/Gród Żmijowy.md", "Postacie/Ala.md", "Postacie/Borys.md"], CollectionOrdering.Matching);
}