using Scrivener.Tests.Common.Composition.Services;
using Scrivener.Tests.Integration.Exchange;
using Scrivener.Wiki.Synchronization.Models;

using TUnit.Assertions.Enums;

namespace Scrivener.Tests.Integration.Synchronization.WhenPulling;

public sealed class ForChangedArticle : WikiExchangeTestBase
{
    [Test]
    public async Task UpdatesDocument_AndUndoRestoresBothSides()
    {
        var id = await Imported();
        await EditArticle("Twardy podział wiersza.", "Changed in the wiki: źdźbło.");
        await EditArticle("[postać, rzeka/przewoźnicy]", "[postać, new łódź]");
        await EditArticle("zna *każdy* nurt", "zna *almost każdy* nurt");
        await Assert.That(State(id)).IsEqualTo(LinkState.Pull);
        var before = State();

        var result = Sync.Pull(Opened, Store, id, OtherSideChanges.Protect);

        var item = Opened.Find(id);
        await Assert.That(result.Difference).Contains("+ Changed in the wiki: źdźbło.");
        await Assert.That(Opened.ReadContent(item).PlainText).Contains("Changed in the wiki: źdźbło.");
        await Assert.That(Opened.ReadSynopsis(item)).IsEqualTo("Przewoźniczka: zna *almost każdy* nurt.");
        await Assert.That(Opened.Definitions.KeywordsOf(item)).IsEquivalentTo(["postać", "new łódź"], CollectionOrdering.Matching);
        await Assert.That(State(id)).IsEqualTo(LinkState.Synced);
        await Assert.That(TestParts.Integrity.Run(Opened)).IsEmpty();

        Writer.UndoLast(Opened);
        await Assert.That(State()).IsEquivalentTo(before);
        await Assert.That(State(id)).IsEqualTo(LinkState.Pull);
    }
}