using Scrivener.Tests.Common.Composition.Services;
using Scrivener.Tests.Common.Project.Services;

using TUnit.Assertions.Enums;

namespace Scrivener.Tests.Integration.Storage.WhenLinkingArticle;

public sealed class ShouldChangeOnlyItsBlock
{
    /// <summary>A link changes only its own block in the file, and removing it restores the original byte for byte.</summary>
    [Test]
    [Arguments("markdown")]
    [Arguments("wikilinks")]
    public async Task InEveryFixtureArticle(string dialect)
    {
        var fixtures = TestParts.Wiki(Path.Combine(TestProject.FixturesDirectory, "wiki", dialect));
        foreach (var article in fixtures.List().Select(fixtures.Read).Where(a => a.FrontMatterError is null))
        {
            var original = article.WithoutLink();
            var linked = original.WithLink("p", TestProject.Scene1, DateTimeOffset.UnixEpoch);
            var again = linked.WithLink("p", TestProject.Scene2, DateTimeOffset.UnixEpoch);

            await Assert.That(linked.WithoutLink().ToBytes()).IsEquivalentTo(original.ToBytes(), CollectionOrdering.Matching);
            await Assert.That(again.WithoutLink().ToBytes()).IsEquivalentTo(original.ToBytes(), CollectionOrdering.Matching);
            await Assert.That(again.SyncHash).IsEqualTo(original.SyncHash);
            await Assert.That(again.Link!.DocumentId).IsEqualTo(TestProject.Scene2);
        }
    }
}