using Scrivener.Tests.Common.Project.Services;
using Scrivener.Wiki.Storage.Models;

using TUnit.Assertions.Enums;

namespace Scrivener.Tests.Integration.Storage.WhenReadingArticle;

public sealed class ForFrontMatter : WikiReadingTestBase
{
    [Test]
    public async Task IsRead()
    {
        var ala = Store("markdown").Read("Postacie/Ala");
        await Assert.That(ala.Path).IsEqualTo("Postacie/Ala.md");
        await Assert.That(ala.Title).IsEqualTo("Ala z Przystani");
        await Assert.That(ala.Summary).IsEqualTo("Przewoźniczka: zna *każdy* nurt.");
        await Assert.That(ala.Tags).IsEquivalentTo(["postać", "rzeka/przewoźnicy"], CollectionOrdering.Matching);
        await Assert.That(ala.Link).IsNull();
        await Assert.That(ala.Body).StartsWith("# Ala");

        var borys = Store("markdown").Read("Postacie\\Borys.md");
        await Assert.That(borys.Title).IsEqualTo("Borys");
        await Assert.That(borys.Tags).IsEquivalentTo(["postać", "borys"], CollectionOrdering.Matching);
        await Assert.That(borys.Link).IsEqualTo(new ScrivenerLink("11111111-2222-3333-4444-555555555555", TestProject.Scene1, "2026-12-23T10:00:00Z", "abc"));
    }

    [Test]
    [Arguments("Horizontal rules", false)]
    [Arguments("Miejsca/Gród Żmijowy", false)]
    [Arguments("Empty", false)]
    [Arguments("Broken", true)]
    public async Task LeavesArticleReadableWhenMissingOrBroken(string path, bool isBroken)
    {
        var article = Store("markdown").Read(path);

        await Assert.That(article.FrontMatterError is not null).IsEqualTo(isBroken);
        await Assert.That(article.Title).IsEqualTo(path.Split('/')[^1]);
        await Assert.That(article.FrontMatter.Length > 0).IsEqualTo(isBroken);
    }
}