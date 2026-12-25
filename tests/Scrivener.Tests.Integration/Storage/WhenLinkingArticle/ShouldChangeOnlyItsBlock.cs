using Scrivener.Tests.Common.Composition.Services;
using Scrivener.Tests.Common.Project.Services;
using Scrivener.Tests.Integration.Exchange;

namespace Scrivener.Tests.Integration.Storage.WhenLinkingArticle;

public sealed class ShouldChangeOnlyItsBlock : WikiExchangeTestBase
{
    /// <summary>A link changes only its own block in the file, and removing it restores the original byte for byte.</summary>
    [Theory]
    [InlineData("markdown")]
    [InlineData("wikilinks")]
    public void InEveryFixtureArticle(string dialect)
    {
        var fixtures = TestParts.Wiki(Path.Combine(TestProject.FixturesDirectory, "wiki", dialect));
        foreach (var article in fixtures.List().Select(fixtures.Read).Where(a => a.FrontMatterError is null))
        {
            var original = article.WithoutLink();
            var linked = original.WithLink("p", TestProject.Scene1, DateTimeOffset.UnixEpoch);
            var again = linked.WithLink("p", TestProject.Scene2, DateTimeOffset.UnixEpoch);

            Assert.Equal(original.ToBytes(), linked.WithoutLink().ToBytes());
            Assert.Equal(original.ToBytes(), again.WithoutLink().ToBytes());
            Assert.Equal(original.SyncHash, again.SyncHash);
            Assert.Equal(TestProject.Scene2, again.Link!.DocumentId);
        }
    }
}