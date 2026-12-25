using Scrivener.Tests.Integration.Exchange;
using Scrivener.Wiki.Synchronization.Models;

namespace Scrivener.Tests.Integration.Synchronization.WhenReadingLinkStatus;

public sealed class ForMissingJournal : WikiExchangeTestBase
{
    [Test]
    public async Task UnchangedArticleIsStillTheReference()
    {
        var id = await Imported();
        Directory.Delete(Options.BackupDirectory!, recursive: true);
        await Assert.That(State(id)).IsEqualTo(LinkState.Synced);

        await EditDocument(id, "Drugi wiersz", "Another line");
        await Assert.That(State(id)).IsEqualTo(LinkState.Push);

        await EditArticle("Drugi wiersz", "Line from the wiki");
        await Assert.That(State(id)).IsEqualTo(LinkState.Broken);
    }
}