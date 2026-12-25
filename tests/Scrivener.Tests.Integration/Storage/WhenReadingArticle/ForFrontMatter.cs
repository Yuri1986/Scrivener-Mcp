using Scrivener.Tests.Common.Project.Services;
using Scrivener.Wiki.Storage.Models;

namespace Scrivener.Tests.Integration.Storage.WhenReadingArticle;

public sealed class ForFrontMatter : WikiReadingTestBase
{
    [Fact]
    public void IsRead()
    {
        var ala = Store("markdown").Read("Postacie/Ala");
        Assert.Equal("Postacie/Ala.md", ala.Path);
        Assert.Equal("Ala z Przystani", ala.Title);
        Assert.Equal("Przewoźniczka: zna *każdy* nurt.", ala.Summary);
        Assert.Equal(["postać", "rzeka/przewoźnicy"], ala.Tags);
        Assert.Null(ala.Link);
        Assert.StartsWith("# Ala", ala.Body, StringComparison.Ordinal);

        var borys = Store("markdown").Read("Postacie\\Borys.md");
        Assert.Equal("Borys", borys.Title);
        Assert.Equal(["postać", "borys"], borys.Tags);
        Assert.Equal(new ScrivenerLink("11111111-2222-3333-4444-555555555555", TestProject.Scene1, "2026-12-23T10:00:00Z", "abc"), borys.Link);
    }

    [Theory]
    [InlineData("Horizontal rules", false)]
    [InlineData("Miejsca/Gród Żmijowy", false)]
    [InlineData("Empty", false)]
    [InlineData("Broken", true)]
    public void LeavesArticleReadableWhenMissingOrBroken(string path, bool isBroken)
    {
        var article = Store("markdown").Read(path);

        Assert.Equal(isBroken, article.FrontMatterError is not null);
        Assert.Equal(path.Split('/')[^1], article.Title);
        Assert.Equal(isBroken, article.FrontMatter.Length > 0);
    }
}