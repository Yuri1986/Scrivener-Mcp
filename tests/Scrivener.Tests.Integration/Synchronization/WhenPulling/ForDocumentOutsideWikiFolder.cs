using Scrivener.Tests.Integration.Exchange;
using Scrivener.Wiki.Synchronization.Models;

namespace Scrivener.Tests.Integration.Synchronization.WhenPulling;

public sealed class ForDocumentOutsideWikiFolder : WikiExchangeTestBase
{
    /// <summary>A document by the author exported to the wiki lies outside the wiki folder, so a pull does not change it.</summary>
    [Test]
    public async Task IsRefused()
    {
        var id = Opened.Find("Nowy dokument ą").Id;
        Exchange.Export(Opened, Store, id, "Page");
        await Assert.That(State(id)).IsEqualTo(LinkState.Synced);
        File.AppendAllText(Article("Page.md"), "\nAn addition in the wiki.\n");
        var before = State();

        await Assert.That(State(id)).IsEqualTo(LinkState.Pull);
        await Refused("is not among the pages", () => Sync.Pull(Opened, Store, id, OtherSideChanges.Protect));
        await Assert.That(State()).IsEquivalentTo(before);
    }
}