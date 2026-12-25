using Scrivener.Tests.Common.Composition.Services;
using Scrivener.Tests.Integration.Exchange;
using Scrivener.Wiki.Synchronization.Models;

namespace Scrivener.Tests.Integration.Synchronization.WhenPulling;

public sealed class ForChangedArticle : WikiExchangeTestBase
{
    [Fact]
    public void UpdatesDocument_AndUndoRestoresBothSides()
    {
        var id = Imported();
        EditArticle("Twardy podział wiersza.", "Changed in the wiki: źdźbło.");
        EditArticle("[postać, rzeka/przewoźnicy]", "[postać, new łódź]");
        EditArticle("zna *każdy* nurt", "zna *almost każdy* nurt");
        Assert.Equal(LinkState.Pull, State(id));
        var before = State();

        var result = Sync.Pull(Opened, Store, id, OtherSideChanges.Protect);

        var item = Opened.Find(id);
        Assert.Contains("+ Changed in the wiki: źdźbło.", result.Difference, StringComparison.Ordinal);
        Assert.Contains("Changed in the wiki: źdźbło.", Opened.ReadContent(item).PlainText, StringComparison.Ordinal);
        Assert.Equal("Przewoźniczka: zna *almost każdy* nurt.", Opened.ReadSynopsis(item));
        Assert.Equal(["postać", "new łódź"], Opened.Definitions.KeywordsOf(item));
        Assert.Equal(LinkState.Synced, State(id));
        Assert.Empty(TestParts.Integrity.Run(Opened));

        Writer.UndoLast(Opened);
        Assert.Equal(before, State());
        Assert.Equal(LinkState.Pull, State(id));
    }
}