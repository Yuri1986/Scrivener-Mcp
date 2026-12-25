using Scrivener.Tests.Integration.Exchange;
using Scrivener.Wiki.Synchronization.Models;

namespace Scrivener.Tests.Integration.Synchronization.WhenBothSidesDiffer;

public sealed class ShouldOverwriteNothingUntilForced : WikiExchangeTestBase
{
    [Fact]
    public void ForOppositeDirection()
    {
        var id = Imported();
        EditDocument(id, "Drugi wiersz", "Another line");
        Refused("push_to_wiki", () => Sync.Pull(Opened, Store, id, OtherSideChanges.Protect));
        Sync.Pull(Opened, Store, id, OtherSideChanges.Discard);
        Assert.Contains("Drugi wiersz", Opened.ReadContent(Opened.Find(id)).PlainText, StringComparison.Ordinal);

        EditArticle("Drugi wiersz", "Line from the wiki");
        Refused("pull_from_wiki", () => Sync.Push(Opened, Store, id, PushStep.Write, OtherSideChanges.Protect));
        Sync.Push(Opened, Store, id, PushStep.Write, OtherSideChanges.Discard);
        Assert.Contains("Drugi wiersz", Store.Read(Ala).Body, StringComparison.Ordinal);
        Assert.Equal(LinkState.Synced, State(id));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void ForConflict(bool keepWiki)
    {
        var id = Imported();
        EditDocument(id, "Drugi wiersz", "Line from Scrivener");
        EditArticle("Drugi wiersz", "Line from the wiki");
        Assert.Equal(LinkState.Conflict, State(id));
        var before = State();

        Sync.Push(Opened, Store, id, PushStep.Preview, OtherSideChanges.Protect);
        Assert.Equal(before, State());

        var result = Sync.Pull(Opened, Store, id, OtherSideChanges.Protect);
        Assert.Contains("CONFLICT", result.Outcome, StringComparison.Ordinal);
        Assert.Contains("wiki", result.Difference, StringComparison.Ordinal);
        Assert.Contains("Scrivener", result.Difference, StringComparison.Ordinal);
        var after = State();
        var copy = Assert.Single(after.Keys.Except(before.Keys));
        Assert.Matches(@"Ala\.conflict-\d{8}-\d{6}\.md$", copy);
        Assert.Contains("Line from Scrivener", File.ReadAllText(copy), StringComparison.Ordinal);
        Assert.DoesNotContain("scrivener:", File.ReadAllText(copy), StringComparison.Ordinal);
        after.Remove(copy);
        Assert.Equal(before, after);

        // A second attempt does not multiply the copies.
        Sync.Push(Opened, Store, id, PushStep.Write, OtherSideChanges.Protect);
        Assert.Equal(before.Count + 1, State().Count);

        if (keepWiki)
        {
            Sync.Pull(Opened, Store, id, OtherSideChanges.Discard);
        }
        else
        {
            Sync.Push(Opened, Store, id, PushStep.Write, OtherSideChanges.Discard);
        }

        var expected = keepWiki ? "Line from the wiki" : "Line from Scrivener";
        Assert.Contains(expected, Store.Read(Ala).Body, StringComparison.Ordinal);
        Assert.Contains(expected, Opened.ReadContent(Opened.Find(id)).PlainText, StringComparison.Ordinal);
        Assert.Equal(LinkState.Synced, State(id));
    }
}