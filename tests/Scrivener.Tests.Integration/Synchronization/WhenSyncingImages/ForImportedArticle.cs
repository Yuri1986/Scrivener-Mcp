using Scrivener.Core.Common.Exceptions;
using Scrivener.Core.Rtf.Models;
using Scrivener.Tests.Common.Images.Services;
using Scrivener.Tests.Integration.Exchange;
using Scrivener.Wiki.Synchronization.Models;

namespace Scrivener.Tests.Integration.Synchronization.WhenSyncingImages;

public sealed class ForImportedArticle : ArticleViewTestBase
{
    [Theory]
    [InlineData("Next to ![image] he stands.", "Right next to ![image] he sits.", "Right next to ![Ala](../Pictures/ala.jpg \"Portrait\") he sits.")]
    [InlineData("Beginning ą.\n\n![image]", "![image]\n\nBeginning ą.", "![[map żmij.png|300]]\n\nBeginning ą.")]
    [InlineData("Next to ![image] he stands.", "He stands.", "He stands.")]
    public void PushKeepsImageSource(string shown, string changed, string expected)
    {
        var id = ImportWithImages();
        EditWithImages(id, shown, changed);

        Assert.Contains(expected, Pushed(id), StringComparison.Ordinal);
        Assert.DoesNotContain(RtfDocument.ImageText, Store.Read(Ala).Unlinked, StringComparison.Ordinal);
    }

    [Fact]
    public void PullNeverRemovesImageInsertedInScrivener()
    {
        var id = ImportWithImages("Text.\n");
        EditWithImages(id, "Text.", "Text.\n\n![image]");
        var before = Rtf(id);

        Assert.Throws<ScrivenerException>(() => Sync.Pull(Opened, Store, id, OtherSideChanges.Discard));
        Assert.Contains("Text.\n\n![image]", Pushed(id), StringComparison.Ordinal);
        Assert.Throws<ScrivenerException>(() => Sync.Pull(Opened, Store, id, OtherSideChanges.Discard));
        Assert.Equal(before, Rtf(id));
    }

    [Fact]
    public void MissingImageAppearsAfterPull_AndRemovedFileDoesNotChangeStatus()
    {
        var id = ImportWithImages();
        WriteImage("missing.png", TestImages.Png(10, 10));

        Assert.Equal((LinkState.Synced, true), (Status(id).State, Status(id).IsOutdated));
        Sync.Pull(Opened, Store, id, OtherSideChanges.Protect);
        Assert.Equal(3, Read(id).ImageCount);

        File.Delete(Path.Combine(Root, "missing.png"));
        Assert.Equal((LinkState.Synced, false), (Status(id).State, Status(id).IsOutdated));
    }

    [Fact]
    public void ForcedPullReadsReplacedImageAgain()
    {
        var id = ImportWithImages();
        WriteImage("Pictures/ala.jpg", TestImages.Jpeg(300, 200));
        Assert.Contains("no change", Sync.Pull(Opened, Store, id, OtherSideChanges.Protect).Outcome, StringComparison.Ordinal);

        Sync.Pull(Opened, Store, id, OtherSideChanges.Discard);

        Assert.Contains("\\picw300\\pich200", Rtf(id), StringComparison.Ordinal);
        Assert.Equal(LinkState.Synced, Status(id).State);
    }
}