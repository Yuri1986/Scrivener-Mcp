using Scrivener.Tests.Common.Composition.Services;

using TUnit.Assertions.Enums;

namespace Scrivener.Tests.Integration.Exchange.WhenImportingArticle;

public sealed class ForWikiFixture : WikiExchangeTestBase
{
    [Test]
    public async Task CreatesLinkedDocument_AndUndoRestoresBothSides()
    {
        var before = State();
        var result = Exchange.Import(Opened, Store, Ala, "Postacie");

        var item = Opened.Find(result.Id);
        await Assert.That(item.Path).IsEqualTo("Wiki/Postacie/Ala z Przystani");
        await Assert.That(item.IsInDraft).IsFalse();
        await Assert.That(result.CreatedFolders).IsEquivalentTo(["Wiki", "Postacie"], CollectionOrdering.Matching);
        await Assert.That(Opened.ReadSynopsis(item)).IsEqualTo("Przewoźniczka: zna *każdy* nurt.");
        await Assert.That(Opened.Definitions.KeywordsOf(item)).IsEquivalentTo(["postać", "rzeka/przewoźnicy"], CollectionOrdering.Matching);
        await Assert.That(Opened.Definitions.WikiPath(item)).IsEqualTo(Ala);
        await Assert.That(Opened.ReadContent(item).PlainText).Contains("[Borysem](Borys.md)");
        await Assert.That(Opened.ReadContent(item).ToMarkdown()).Contains("Pływa **żółtą łodzią**");
        await Assert.That(TestParts.Integrity.Run(Opened)).IsEmpty();

        var article = Store.Read(Ala);
        await Assert.That((article.Link!.Project, article.Link.DocumentId)).IsEqualTo((Opened.Identifier, item.Id));
        await Assert.That(article.Link.SyncHash).IsEqualTo(article.SyncHash);

        Writer.UndoLast(Opened);
        await Assert.That(State()).IsEquivalentTo(before);
    }

    [Test]
    public async Task RefusesLinkedForeignAndBrokenArticles()
    {
        Exchange.Import(Opened, Store, Ala, null);
        var before = State();

        await Refused("already linked", () => Exchange.Import(Opened, Store, Ala, null));
        await Refused("another project", () => Exchange.Import(Opened, Store, "Postacie/Borys", null));
        await Refused("unreadable", () => Exchange.Import(Opened, Store, "Broken", null));
        await Refused("There is no article", () => Exchange.Import(Opened, Store, "Nobody", null));
        await Assert.That(State()).IsEquivalentTo(before);
    }

    [Test]
    [Arguments("Empty")]
    [Arguments("Horizontal rules")]
    [Arguments("Miejsca/Gród Żmijowy")]
    public async Task HandlesUnusualArticles(string path)
    {
        var before = File.ReadAllBytes(Article(path + ".md"));
        var result = Exchange.Import(Opened, Store, path, null);

        await Assert.That(Opened.Find(result.Id).Title).IsEqualTo(path.Split('/')[^1]);
        Exchange.Unlink(Opened, Store, result.Id);
        await Assert.That(File.ReadAllBytes(Article(path + ".md"))).IsEquivalentTo(before, CollectionOrdering.Matching);
        await Assert.That(Opened.Definitions.WikiPath(Opened.Find(result.Id))).IsNull();
    }
}