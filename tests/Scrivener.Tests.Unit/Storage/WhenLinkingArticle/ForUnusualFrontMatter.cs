using System.Text;

using Scrivener.Core.Common.Exceptions;
using Scrivener.Tests.Common.Composition.Services;
using Scrivener.Tests.Common.Project.Services;

namespace Scrivener.Tests.Unit.Storage.WhenLinkingArticle;

public sealed class ForUnusualFrontMatter
{
    [Theory]
    [InlineData("{title: Ala}\n")]
    [InlineData("title: Ala\nscrivener: {uuid: a,\n  project: b}\nsummary: x\n... \n")]
    [InlineData("scrivener:\n  uuid: a\n# comment\n  project: b\ntitle: Ala\n")]
    public void UnusualFrontMatter_IsKeptOrRefused(string yaml)
    {
        var article = TestParts.Articles.Parse("A.md", Encoding.UTF8.GetBytes($"---\n{yaml}---\ncontent ż\n"));
        try
        {
            var linked = article.WithLink("p", TestProject.Scene1, DateTimeOffset.UnixEpoch);
            Assert.Equal((article.Title, article.Summary, article.Body), (linked.Title, linked.Summary, linked.Body));
        }
        catch (ScrivenerException e)
        {
            Assert.Contains("ront matter", e.Message, StringComparison.Ordinal);
        }
    }
}