using Scrivener.Tests.Common.Composition.Services;
using Scrivener.Tests.Integration.Storage;
using Scrivener.Wiki.Dialects.Models;

using TUnit.Assertions.Enums;

namespace Scrivener.Tests.Integration.Dialects.WhenFindingLinks;

public sealed class ForFixtureArticles : WikiReadingTestBase
{
    [Test]
    public async Task MarkdownDialectFindsAndResolvesLinks()
    {
        var store = Store("markdown");
        var dialect = TestParts.Dialects.Named("markdown");
        var article = store.Read("Postacie/Ala.md");
        var links = dialect.FindLinks(article.Body);

        WikiLink[] expected = [new("Borys.md", "Borysem"), new("../Miejsca/Gród Żmijowy.md", "Grodu Żmijowego"), new("Nikt.md", "brakujący")];
        string?[] targets = ["Postacie/Borys.md", "Miejsca/Gród Żmijowy.md", null];
        await Assert.That(links).IsEquivalentTo(expected, CollectionOrdering.Matching);
        await Assert.That(links.Select(l => dialect.Resolve(l, article.Path, store.List()))).IsEquivalentTo(targets, CollectionOrdering.Matching);
        await Assert.That(dialect.Resolve(new WikiLink("../../Postacie/Ala.md", ""), article.Path, store.List())).IsNull();
        await Assert.That(dialect.FindTags("#tag")).IsEmpty();
    }

    [Test]
    public async Task WikilinksDialectFindsLinksAndTags()
    {
        var store = Store("wikilinks");
        var dialect = TestParts.Dialects.Named("WikiLinks");
        var article = store.Read("Postacie/Ala.md");
        var links = dialect.FindLinks(article.Body);

        WikiLink[] expected =
        [
            new("Borys", "Borys"), new("Gród Żmijowy", "grodu"), new("Miejsca/Gród Żmijowy", "Miejsca/Gród Żmijowy"),
            new("Nieistniejący", "Nieistniejący"), new("Borys.md", "Borys"),
        ];
        string?[] targets = ["Postacie/Borys.md", "Miejsca/Gród Żmijowy.md", "Miejsca/Gród Żmijowy.md", null, "Postacie/Borys.md"];
        await Assert.That(links).IsEquivalentTo(expected, CollectionOrdering.Matching);
        await Assert.That(links.Select(l => dialect.Resolve(l, article.Path, store.List()))).IsEquivalentTo(targets, CollectionOrdering.Matching);
        await Assert.That(dialect.FindTags(article.Body)).IsEquivalentTo(["rzeka/przewoźnicy", "żółty"], CollectionOrdering.Matching);
    }
}