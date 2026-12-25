using Scrivener.Tests.Integration.Exchange;
using Scrivener.Wiki.Synchronization.Models;

namespace Scrivener.Tests.Integration.Synchronization.WhenReadingLinkStatus;

public sealed class ForMissingJournal : WikiExchangeTestBase
{
    [Fact]
    public void UnchangedArticleIsStillTheReference()
    {
        var id = Imported();
        Directory.Delete(Options.BackupDirectory!, recursive: true);
        Assert.Equal(LinkState.Synced, State(id));

        EditDocument(id, "Drugi wiersz", "Another line");
        Assert.Equal(LinkState.Push, State(id));

        EditArticle("Drugi wiersz", "Line from the wiki");
        Assert.Equal(LinkState.Broken, State(id));
    }
}