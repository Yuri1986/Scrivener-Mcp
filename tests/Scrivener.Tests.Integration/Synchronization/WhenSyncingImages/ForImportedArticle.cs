using Scrivener.Core.Common.Exceptions;
using Scrivener.Core.Rtf.Models;
using Scrivener.Tests.Common.Images.Services;
using Scrivener.Tests.Integration.Exchange;
using Scrivener.Wiki.Synchronization.Models;

namespace Scrivener.Tests.Integration.Synchronization.WhenSyncingImages;

public sealed class ForImportedArticle : ArticleViewTestBase
{
    [Test]
    [Arguments("Next to ![image] he stands.", "Right next to ![image] he sits.", "Right next to ![Ala](../Pictures/ala.jpg \"Portrait\") he sits.")]
    [Arguments("Beginning ą.\n\n![image]", "![image]\n\nBeginning ą.", "![[map żmij.png|300]]\n\nBeginning ą.")]
    [Arguments("Next to ![image] he stands.", "He stands.", "He stands.")]
    public async Task PushKeepsImageSource(string shown, string changed, string expected)
    {
        var id = ImportWithImages();
        await EditWithImages(id, shown, changed);

        await Assert.That(await Pushed(id)).Contains(expected);
        await Assert.That(Store.Read(Ala).Unlinked).DoesNotContain(RtfDocument.ImageText);
    }

    [Test]
    public async Task PullNeverRemovesImageInsertedInScrivener()
    {
        var id = ImportWithImages("Text.\n");
        await EditWithImages(id, "Text.", "Text.\n\n![image]");
        var before = Rtf(id);

        Assert.Throws<ScrivenerException>(() => Sync.Pull(Opened, Store, id, OtherSideChanges.Discard));
        await Assert.That(await Pushed(id)).Contains("Text.\n\n![image]");
        Assert.Throws<ScrivenerException>(() => Sync.Pull(Opened, Store, id, OtherSideChanges.Discard));
        await Assert.That(Rtf(id)).IsEqualTo(before);
    }

    [Test]
    public async Task MissingImageAppearsAfterPull_AndRemovedFileDoesNotChangeStatus()
    {
        var id = ImportWithImages();
        WriteImage("missing.png", TestImages.Png(10, 10));

        await Assert.That((Status(id).State, Status(id).IsOutdated)).IsEqualTo((LinkState.Synced, true));
        Sync.Pull(Opened, Store, id, OtherSideChanges.Protect);
        await Assert.That(Read(id).ImageCount).IsEqualTo(3);

        File.Delete(Path.Combine(Root, "missing.png"));
        await Assert.That((Status(id).State, Status(id).IsOutdated)).IsEqualTo((LinkState.Synced, false));
    }

    [Test]
    public async Task ForcedPullReadsReplacedImageAgain()
    {
        var id = ImportWithImages();
        WriteImage("Pictures/ala.jpg", TestImages.Jpeg(300, 200));
        await Assert.That(Sync.Pull(Opened, Store, id, OtherSideChanges.Protect).Outcome).IsEqualTo(SyncOutcome.Unchanged);

        Sync.Pull(Opened, Store, id, OtherSideChanges.Discard);

        await Assert.That(Rtf(id)).Contains("\\picw300\\pich200");
        await Assert.That(Status(id).State).IsEqualTo(LinkState.Synced);
    }
}