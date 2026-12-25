using Scrivener.Tests.Integration.Exchange;
using Scrivener.Wiki.Synchronization.Models;

namespace Scrivener.Tests.Integration.Synchronization.WhenPulling;

public sealed class ForDocumentOutsideWikiFolder : WikiExchangeTestBase
{
    /// <summary>A document by the author exported to the wiki lies outside the wiki folder, so a pull does not change it.</summary>
    [Fact]
    public void IsRefused()
    {
        var id = Opened.Find("Nowy dokument ą").Id;
        Exchange.Export(Opened, Store, id, "Page");
        Assert.Equal(LinkState.Synced, State(id));
        File.AppendAllText(Article("Page.md"), "\nAn addition in the wiki.\n");
        var before = State();

        Assert.Equal(LinkState.Pull, State(id));
        Refused("is not among the pages", () => Sync.Pull(Opened, Store, id, OtherSideChanges.Protect));
        Assert.Equal(before, State());
    }
}