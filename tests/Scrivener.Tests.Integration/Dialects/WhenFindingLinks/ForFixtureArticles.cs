using Scrivener.Tests.Common.Composition.Services;
using Scrivener.Tests.Integration.Storage;
using Scrivener.Wiki.Dialects.Models;

namespace Scrivener.Tests.Integration.Dialects.WhenFindingLinks;

public sealed class ForFixtureArticles : WikiReadingTestBase
{
    [Fact]
    public void MarkdownDialectFindsAndResolvesLinks()
    {
        var store = Store("markdown");
        var dialect = TestParts.Dialects.Named("markdown");
        var article = store.Read("Postacie/Ala.md");
        var links = dialect.FindLinks(article.Body);

        Assert.Equal([new("Borys.md", "Borysem"), new("../Miejsca/Gród Żmijowy.md", "Grodu Żmijowego"), new("Nikt.md", "brakujący")], links);
        Assert.Equal(["Postacie/Borys.md", "Miejsca/Gród Żmijowy.md", null], links.Select(l => dialect.Resolve(l, article.Path, store.List())));
        Assert.Null(dialect.Resolve(new WikiLink("../../Postacie/Ala.md", ""), article.Path, store.List()));
        Assert.Empty(dialect.FindTags("#tag"));
    }

    [Fact]
    public void WikilinksDialectFindsLinksAndTags()
    {
        var store = Store("wikilinks");
        var dialect = TestParts.Dialects.Named("WikiLinks");
        var article = store.Read("Postacie/Ala.md");
        var links = dialect.FindLinks(article.Body);

        Assert.Equal(
            [
                new("Borys", "Borys"), new("Gród Żmijowy", "grodu"), new("Miejsca/Gród Żmijowy", "Miejsca/Gród Żmijowy"),
                new("Nieistniejący", "Nieistniejący"), new("Borys.md", "Borys"),
            ],
            links);
        Assert.Equal(
            ["Postacie/Borys.md", "Miejsca/Gród Żmijowy.md", "Miejsca/Gród Żmijowy.md", null, "Postacie/Borys.md"],
            links.Select(l => dialect.Resolve(l, article.Path, store.List())));
        Assert.Equal(["rzeka/przewoźnicy", "żółty"], dialect.FindTags(article.Body));
    }
}