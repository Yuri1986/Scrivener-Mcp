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
    [Test]
    public async Task LinkInFlowStyle_IsReplacedAndTheOtherFieldsStay()
    {
        var article = Article("title: Ala\nscrivener: {uuid: a,\n  project: b}\nsummary: x\n... \n");

        var linked = article.WithLink("p", TestProject.Scene1, DateTimeOffset.UnixEpoch);

        await Assert.That((linked.Title, linked.Summary, linked.Body)).IsEqualTo(("Ala", "x", article.Body));
        await Assert.That((linked.Link!.Project, linked.Link.DocumentId)).IsEqualTo(("p", TestProject.Scene1));
    }

    /// <summary>Where the link block cannot be told apart from the author's text, nothing is rewritten.</summary>
    [Test]
    [Arguments("{title: Ala}\n")]
    [Arguments("scrivener:\n  uuid: a\n# comment\n  project: b\ntitle: Ala\n")]
    public async Task LayoutThatHidesTheLinkBlock_IsRefused(string yaml)
    {
        var article = Article(yaml);

        var error = Assert.Throws<ScrivenerException>(() => article.WithLink("p", TestProject.Scene1, DateTimeOffset.UnixEpoch));

        await Assert.That(error.Message).Contains("unsafe to add the link");
    }
}