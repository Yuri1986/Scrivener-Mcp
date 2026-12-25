using Scrivener.Tests.Common.Composition.Services;
using Scrivener.Tests.Integration.Exchange;
using Scrivener.Wiki.Synchronization.Models;

namespace Scrivener.Tests.Integration.Synchronization.WhenResolvingDifferences;

public sealed class ForChosenSides : WikiExchangeTestBase
{
    [Test]
    public async Task ListsEveryPlaceWithBothVersions_AndWritesNothing()
    {
        var id = await Conflicting();
        var before = State();

        var differences = Sync.Compare(Opened, Store, id).Differences;

        await Assert.That(State()).IsEquivalentTo(before);
        await Assert.That(differences.Select(d => d.Number)).IsEquivalentTo([1, 2, 3, 4]);
        await Assert.That(differences[0]).IsEqualTo(new ArticleDifference(
            1, ArticlePart.Content, "Ala z Przystani", "Line from the wiki tego samego akapitu.  ", "Line from Scrivener tego samego akapitu.", ChangedIn.Both));
        await Assert.That(differences[1]).IsEqualTo(new ArticleDifference(
            2, ArticlePart.Content, "Ala z Przystani", "Twardy podział wiersza.", "Changed łódź in Scrivener.", ChangedIn.Scrivener));
        await Assert.That(differences[2]).IsEqualTo(new ArticleDifference(
            3, ArticlePart.Content, "Ala z Przystani", "* star in the wiki", "* punkt gwiazdką", ChangedIn.Wiki));
        await Assert.That(differences[3]).IsEqualTo(new ArticleDifference(
            4, ArticlePart.Synopsis, "", "Przewoźniczka: zna *każdy* nurt.", "Synopsis from Scrivener", ChangedIn.Scrivener));
    }

    [Test]
    public async Task WritesOneCommonVersion_AndUndoRestoresBothSides()
    {
        var id = await Conflicting();
        var before = State();

        Resolve(id, ArticleSide.Wiki, ArticleSide.Scrivener, ArticleSide.Wiki, ArticleSide.Scrivener);

        var item = Opened.Find(id);
        foreach (var text in new[] { Store.Read(Ala).Body, Opened.ReadContent(item).PlainText })
        {
            await Assert.That(text).Contains("Line from the wiki");
            await Assert.That(text).Contains("Changed łódź in Scrivener.");
            await Assert.That(text).Contains("star in the wiki");
            await Assert.That(text).DoesNotContain("Line from Scrivener");
            await Assert.That(text).DoesNotContain("Twardy podział wiersza.");
        }

        await Assert.That(Store.Read(Ala).Summary).IsEqualTo("Synopsis from Scrivener");
        await Assert.That(Opened.ReadSynopsis(item)).IsEqualTo("Synopsis from Scrivener");
        await Assert.That(Store.Read(Ala).Text).Contains("# komentarz użytkownika");
        await Assert.That(State(id)).IsEqualTo(LinkState.Synced);
        await Assert.That(TestParts.Integrity.Run(Opened)).IsEmpty();

        Writer.UndoLast(Opened);
        await Assert.That(State()).IsEquivalentTo(before);
        await Assert.That(State(id)).IsEqualTo(LinkState.Conflict);
    }

    [Test]
    public async Task AllFromScrivener_LeavesDocumentUntouched()
    {
        var id = await Conflicting();
        var content = File.ReadAllBytes(Fixture.DataFile(id, "content.rtf"));

        Resolve(id, ArticleSide.Scrivener, ArticleSide.Scrivener, ArticleSide.Scrivener, ArticleSide.Scrivener);

        await Assert.That(File.ReadAllBytes(Fixture.DataFile(id, "content.rtf"))).IsEquivalentTo(content);
        await Assert.That(Store.Read(Ala).Body).Contains("Line from Scrivener");
        await Assert.That(State(id)).IsEqualTo(LinkState.Synced);
    }

    [Test]
    public async Task AllFromWiki_KeepsArticleText()
    {
        var id = await Conflicting();
        var article = Store.Read(Ala).Unlinked;

        Resolve(id, ArticleSide.Wiki, ArticleSide.Wiki, ArticleSide.Wiki, ArticleSide.Wiki);

        await Assert.That(Store.Read(Ala).Unlinked).IsEqualTo(article);
        await Assert.That(Opened.ReadContent(Opened.Find(id)).PlainText).Contains("Twardy podział wiersza.");
        await Assert.That(State(id)).IsEqualTo(LinkState.Synced);
    }

    [Test]
    public async Task ParagraphRemovedOnOneSideCanStayRemoved()
    {
        var id = await Imported();
        await EditArticle("[Przypis odwołaniem][ref]\n\n", "");
        await EditDocument(id, "Drugi wiersz", "Line from Scrivener");
        var removed = Sync.Compare(Opened, Store, id).Differences.Single(d => d.ChangedIn == ChangedIn.Wiki);
        await Assert.That(removed.Wiki).IsEqualTo("");
        await Assert.That(removed.Scrivener).IsEqualTo("[Przypis odwołaniem][ref]");

        Resolve(id, ArticleSide.Scrivener, ArticleSide.Wiki);

        await Assert.That(Opened.ReadContent(Opened.Find(id)).PlainText).DoesNotContain("Przypis odwołaniem");
        await Assert.That(Store.Read(Ala).Body).Contains("Line from Scrivener");
        await Assert.That(State(id)).IsEqualTo(LinkState.Synced);
    }

    [Test]
    public async Task SameChangeOnBothSidesNeedsNoChoice()
    {
        var id = await Imported();
        await EditArticle("Drugi wiersz", "The same line");
        await EditDocument(id, "Drugi wiersz", "The same line");
        await Assert.That(State(id)).IsEqualTo(LinkState.Conflict);

        Resolve(id);

        await Assert.That(State(id)).IsEqualTo(LinkState.Synced);
    }

    private async Task<string> Conflicting()
    {
        var id = await Imported();
        Editor.SetSynopsis(Opened, id, "Synopsis from Scrivener");
        await EditDocument(id, "Drugi wiersz", "Line from Scrivener");
        await EditDocument(id, @"Twardy podzia\u322\'3F wiersza.", @"Changed \u322\'3F\u243\'3Fd\u378\'3F in Scrivener.");
        await EditArticle("Drugi wiersz", "Line from the wiki");
        await EditArticle("* punkt gwiazdką", "* star in the wiki");
        await Assert.That(State(id)).IsEqualTo(LinkState.Conflict);
        return id;
    }

    private void Resolve(string id, params ArticleSide[] sides) => Sync.Resolve(
        Opened, Store, id, Sync.Compare(Opened, Store, id).Version, sides.Index().ToDictionary(s => s.Index + 1, s => s.Item));
}