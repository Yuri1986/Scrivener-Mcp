using Scrivener.Tests.Integration.Exchange;
using Scrivener.Wiki.Synchronization.Models;

namespace Scrivener.Tests.Integration.Synchronization.WhenPullingAll;

public sealed class ForRefusedDocument : WikiExchangeTestBase
{
    /// <summary>One document lies outside the wiki folder, so its pull is refused. The other one is still updated.</summary>
    [Test]
    public async Task DoesNotStopTheOthers()
    {
        var imported = await Imported();
        var outside = Opened.Find("Nowy dokument ą").Id;
        Exchange.Export(Opened, Store, outside, "Page");
        File.AppendAllText(Article("Page.md"), "\nAn addition in the wiki.\n");
        File.AppendAllText(Article(Ala), "\nAnother addition in the wiki.\n");

        var attempts = Sync.PullAll(Opened, Store);

        await Assert.That(attempts.Count).IsEqualTo(2);
        var refused = attempts.Single(a => a.Pair.DocumentId == outside);
        var updated = attempts.Single(a => a.Pair.DocumentId == imported);
        await Assert.That(refused.Result).IsNull();
        await Assert.That(refused.Refusal).Contains("is not among the pages");
        await Assert.That(updated.Refusal).IsNull();
        await Assert.That(updated.Result!.Outcome).IsEqualTo(SyncOutcome.Updated);
        await Assert.That(State(imported)).IsEqualTo(LinkState.Synced);
        await Assert.That(State(outside)).IsEqualTo(LinkState.Pull);
    }
}