using Scrivener.Tests.Common.Composition.Services;

namespace Scrivener.Tests.Integration.Exchange.WhenImportingArticle;

public sealed class ForWikiFixture : WikiExchangeTestBase
{
    [Fact]
    public void CreatesLinkedDocument_AndUndoRestoresBothSides()
    {
        var before = State();
        var result = Exchange.Import(Opened, Store, Ala, "Postacie");

        var item = Opened.Find(result.Id);
        Assert.Equal("Wiki/Postacie/Ala z Przystani", item.Path);
        Assert.False(item.IsInDraft);
        Assert.Equal(["Wiki", "Postacie"], result.CreatedFolders);
        Assert.Equal("Przewoźniczka: zna *każdy* nurt.", Opened.ReadSynopsis(item));
        Assert.Equal(["postać", "rzeka/przewoźnicy"], Opened.Definitions.KeywordsOf(item));
        Assert.Equal(Ala, Opened.Definitions.WikiPath(item));
        Assert.Contains("[Borysem](Borys.md)", Opened.ReadContent(item).PlainText, StringComparison.Ordinal);
        Assert.Contains("Pływa **żółtą łodzią**", Opened.ReadContent(item).ToMarkdown(), StringComparison.Ordinal);
        Assert.Empty(TestParts.Integrity.Run(Opened));

        var article = Store.Read(Ala);
        Assert.Equal((Opened.Identifier, item.Id), (article.Link!.Project, article.Link.DocumentId));
        Assert.Equal(article.SyncHash, article.Link.SyncHash);

        Writer.UndoLast(Opened);
        Assert.Equal(before, State());
    }

    [Fact]
    public void RefusesLinkedForeignAndBrokenArticles()
    {
        Exchange.Import(Opened, Store, Ala, null);
        var before = State();

        Refused("already linked", () => Exchange.Import(Opened, Store, Ala, null));
        Refused("another project", () => Exchange.Import(Opened, Store, "Postacie/Borys", null));
        Refused("unreadable", () => Exchange.Import(Opened, Store, "Broken", null));
        Refused("There is no article", () => Exchange.Import(Opened, Store, "Nobody", null));
        Assert.Equal(before, State());
    }

    [Theory]
    [InlineData("Empty")]
    [InlineData("Horizontal rules")]
    [InlineData("Miejsca/Gród Żmijowy")]
    public void HandlesUnusualArticles(string path)
    {
        var before = File.ReadAllBytes(Article(path + ".md"));
        var result = Exchange.Import(Opened, Store, path, null);

        Assert.Equal(path.Split('/')[^1], Opened.Find(result.Id).Title);
        Exchange.Unlink(Opened, Store, result.Id);
        Assert.Equal(before, File.ReadAllBytes(Article(path + ".md")));
        Assert.Null(Opened.Definitions.WikiPath(Opened.Find(result.Id)));
    }
}