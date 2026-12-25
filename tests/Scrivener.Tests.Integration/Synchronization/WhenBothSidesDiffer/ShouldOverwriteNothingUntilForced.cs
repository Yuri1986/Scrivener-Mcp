using Scrivener.Tests.Integration.Exchange;
using Scrivener.Wiki.Synchronization.Models;

namespace Scrivener.Tests.Integration.Synchronization.WhenBothSidesDiffer;

public sealed class ShouldOverwriteNothingUntilForced : WikiExchangeTestBase
{
    [Test]
    public async Task ForOppositeDirection()
    {
        var id = await Imported();
        await EditDocument(id, "Drugi wiersz", "Another line");
        await Refused("push_to_wiki", () => Sync.Pull(Opened, Store, id, OtherSideChanges.Protect));
        Sync.Pull(Opened, Store, id, OtherSideChanges.Discard);
        await Assert.That(Opened.ReadContent(Opened.Find(id)).PlainText).Contains("Drugi wiersz");

        await EditArticle("Drugi wiersz", "Line from the wiki");
        await Refused("pull_from_wiki", () => Sync.Push(Opened, Store, id, PushStep.Write, OtherSideChanges.Protect));
        Sync.Push(Opened, Store, id, PushStep.Write, OtherSideChanges.Discard);
        await Assert.That(Store.Read(Ala).Body).Contains("Drugi wiersz");
        await Assert.That(State(id)).IsEqualTo(LinkState.Synced);
    }

    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task ForConflict(bool keepWiki)
    {
        var id = await Imported();
        await EditDocument(id, "Drugi wiersz", "Line from Scrivener");
        await EditArticle("Drugi wiersz", "Line from the wiki");
        await Assert.That(State(id)).IsEqualTo(LinkState.Conflict);
        var before = State();

        Sync.Push(Opened, Store, id, PushStep.Preview, OtherSideChanges.Protect);
        await Assert.That(State()).IsEquivalentTo(before);

        var result = Sync.Pull(Opened, Store, id, OtherSideChanges.Protect);
        await Assert.That(result.Outcome).Contains("CONFLICT");
        await Assert.That(result.Difference).Contains("wiki");
        await Assert.That(result.Difference).Contains("Scrivener");
        var after = State();
        var copy = after.Keys.Except(before.Keys).Single();
        await Assert.That(copy).Matches(@"Ala\.conflict-\d{8}-\d{6}\.md$");
        await Assert.That(File.ReadAllText(copy)).Contains("Line from Scrivener");
        await Assert.That(File.ReadAllText(copy)).DoesNotContain("scrivener:");
        after.Remove(copy);
        await Assert.That(after).IsEquivalentTo(before);

        // A second attempt does not multiply the copies.
        Sync.Push(Opened, Store, id, PushStep.Write, OtherSideChanges.Protect);
        await Assert.That(State().Count).IsEqualTo(before.Count + 1);

        if (keepWiki)
        {
            Sync.Pull(Opened, Store, id, OtherSideChanges.Discard);
        }
        else
        {
            Sync.Push(Opened, Store, id, PushStep.Write, OtherSideChanges.Discard);
        }

        var expected = keepWiki ? "Line from the wiki" : "Line from Scrivener";
        await Assert.That(Store.Read(Ala).Body).Contains(expected);
        await Assert.That(Opened.ReadContent(Opened.Find(id)).PlainText).Contains(expected);
        await Assert.That(State(id)).IsEqualTo(LinkState.Synced);
    }
}