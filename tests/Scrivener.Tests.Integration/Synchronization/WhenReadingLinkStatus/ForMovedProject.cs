using Scrivener.Core.Project.Services;
using Scrivener.Tests.Common.Composition.Services;
using Scrivener.Tests.Integration.Exchange;
using Scrivener.Wiki.Synchronization.Models;

namespace Scrivener.Tests.Integration.Synchronization.WhenReadingLinkStatus;

public sealed class ForMovedProject : WikiExchangeTestBase
{
    [Test]
    public async Task ChangedArticleCanBePulled()
    {
        var id = await Imported();
        await EditArticle("Drugi wiersz", "Line from the wiki");
        var moved = Move();

        await Assert.That(Status(moved, id)).IsEqualTo(LinkState.Pull);
        Sync.Pull(moved, Store, id, OtherSideChanges.Protect);

        await Assert.That(moved.ReadContent(moved.Find(id)).PlainText).Contains("Line from the wiki");
        await Assert.That(Status(moved, id)).IsEqualTo(LinkState.Synced);
    }

    [Test]
    public async Task ChangesOnBothSidesAreConflict()
    {
        var id = await Imported();
        await EditArticle("Drugi wiersz", "Line from the wiki");
        await EditDocument(id, "Drugi wiersz", "Another line");

        await Assert.That(Status(Move(), id)).IsEqualTo(LinkState.Conflict);
    }

    [Test]
    public async Task StateThatIsNotFromTheLastExchangeIsNotUsed()
    {
        var id = await Imported();
        await EditArticle("Drugi wiersz", "Line from the wiki");
        await EditArticle("sync_hash: ", "sync_hash: 0");

        await Assert.That(Status(Move(), id)).IsEqualTo(LinkState.Broken);
    }

    private ScrivenerProject Move()
    {
        var target = Path.Combine(Fixture.Root, "Other folder ł", Path.GetFileName(Fixture.DirectoryPath));
        Directory.CreateDirectory(Path.GetDirectoryName(target)!);
        Directory.Move(Fixture.DirectoryPath, target);
        return TestParts.Loader.Open(target);
    }

    private LinkState Status(ScrivenerProject project, string id) => Links.Status(project, Store, id, null).Single().State;
}