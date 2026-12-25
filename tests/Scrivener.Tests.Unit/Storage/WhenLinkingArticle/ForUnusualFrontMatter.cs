using System.Text;

using Scrivener.Core.Common.Exceptions;
using Scrivener.Tests.Common.Composition.Services;
using Scrivener.Tests.Common.Project.Services;
using Scrivener.Wiki.Storage.Models;

namespace Scrivener.Tests.Unit.Storage.WhenLinkingArticle;

public sealed class ForUnusualFrontMatter
{
    private static WikiArticle Article(string yaml) => TestParts.Articles.Parse("A.md", Encoding.UTF8.GetBytes($"---\n{yaml}---\ncontent ż\n"));

    /// <summary>An earlier link written in flow style on several lines is replaced as one block, and the author's fields around it stay.</summary>
    [Fact]
    public void LinkInFlowStyle_IsReplacedAndTheOtherFieldsStay()
    {
        var article = Article("title: Ala\nscrivener: {uuid: a,\n  project: b}\nsummary: x\n... \n");

        var linked = article.WithLink("p", TestProject.Scene1, DateTimeOffset.UnixEpoch);

        Assert.Equal(("Ala", "x", article.Body), (linked.Title, linked.Summary, linked.Body));
        Assert.Equal(("p", TestProject.Scene1), (linked.Link!.Project, linked.Link.DocumentId));
    }

    /// <summary>Where the link block cannot be told apart from the author's text, nothing is rewritten.</summary>
    [Theory]
    [InlineData("{title: Ala}\n")]
    [InlineData("scrivener:\n  uuid: a\n# comment\n  project: b\ntitle: Ala\n")]
    public void LayoutThatHidesTheLinkBlock_IsRefused(string yaml)
    {
        var article = Article(yaml);

        var error = Assert.Throws<ScrivenerException>(() => article.WithLink("p", TestProject.Scene1, DateTimeOffset.UnixEpoch));

        Assert.Contains("unsafe to add the link", error.Message, StringComparison.Ordinal);
    }
}