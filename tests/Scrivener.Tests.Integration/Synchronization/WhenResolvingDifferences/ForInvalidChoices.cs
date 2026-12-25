using Scrivener.Tests.Integration.Exchange;
using Scrivener.Wiki.Synchronization.Models;

namespace Scrivener.Tests.Integration.Synchronization.WhenResolvingDifferences;

public sealed class ForInvalidChoices : WikiExchangeTestBase
{
    [Test]
    [Arguments(new int[0], "No side was chosen for: 1")]
    [Arguments(new[] { 1, 2 }, "no difference with the number: 2")]
    public async Task AreRefused(int[] numbers, string expected)
    {
        var id = await Conflicting();
        var version = Sync.Compare(Opened, Store, id).Version;

        await RefusedWithoutChange(expected, id, version, numbers);
    }

    [Test]
    public async Task ListThatIsOutOfDateIsRefused()
    {
        var id = await Conflicting();
        var version = Sync.Compare(Opened, Store, id).Version;
        await EditArticle("Line from the wiki", "A later line from the wiki");

        await RefusedWithoutChange("has changed since that list", id, version, [1]);
    }

    [Test]
    public async Task ImageInsertedInScrivenerIsNotRemoved()
    {
        var id = await Conflicting();
        await EditDocument(id, "Line from Scrivener", @"Line from Scrivener {\pict\pngblip\picwgoal200\pichgoal200 89504e470d0a1a0a}");
        var comparison = Sync.Compare(Opened, Store, id);

        await RefusedWithoutChange("image inserted in Scrivener", id, comparison.Version, [.. comparison.Differences.Select(d => d.Number)]);
    }

    private async Task<string> Conflicting()
    {
        var id = await Imported();
        await EditDocument(id, "Drugi wiersz", "Line from Scrivener");
        await EditArticle("Drugi wiersz", "Line from the wiki");
        return id;
    }

    private async Task RefusedWithoutChange(string expected, string id, string version, int[] numbers)
    {
        var before = State();
        await Refused(expected, () => Sync.Resolve(Opened, Store, id, version, numbers.ToDictionary(n => n, _ => ArticleSide.Wiki)));
        await Assert.That(State()).IsEquivalentTo(before);
    }
}