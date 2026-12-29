using Scrivener.Core.Rtf.Models;
using Scrivener.Tests.Common.Composition.Services;
using Scrivener.Tests.Integration.Exchange;
using Scrivener.Wiki.Synchronization.Models;

namespace Scrivener.Tests.Integration.Synchronization.WhenReadingLinkStatus;

public sealed class ForOutdatedDocument : ArticleViewTestBase
{
    /// <summary>An article imported later becomes clickable after a refresh and does not look like a change by the author.</summary>
    [Test]
    public async Task LaterImportMakesItOutdated_AndPullRefreshesIt()
    {
        var id = Import(Ala);
        await Assert.That(Read(id).PlainText).Contains("with [[Borys]] to");
        await Assert.That(Status(id).IsOutdated).IsFalse();
        var article = Store.Read(Ala).Unlinked;

        Import("Postacie/Borys.md");
        await Assert.That((Status(id).State, Status(id).IsOutdated)).IsEqualTo((LinkState.Synced, true));
        // Without a refresh, a change of another paragraph does not rewrite the links.
        Edit(id, text => text.Replace("No title ł", "Another", StringComparison.Ordinal));
        await Assert.That(Status(id).State).IsEqualTo(LinkState.Push);
        Sync.Push(Opened, Store, id, PushStep.Write, OtherSideChanges.Protect);
        await Assert.That(Store.Read(Ala).Unlinked).IsEqualTo(article.Replace("No title ł", "Another", StringComparison.Ordinal));

        await Assert.That(Sync.Pull(Opened, Store, id, OtherSideChanges.Protect).Outcome).IsEqualTo(SyncOutcome.Refreshed);
        await Assert.That(Read(id).PlainText).Contains("with Borys to");
        await Assert.That((Status(id).State, Status(id).IsOutdated)).IsEqualTo((LinkState.Synced, false));
        Writer.UndoLast(Opened);
        await Assert.That(Status(id).IsOutdated).IsTrue();
    }

    /// <summary>A document from a server version that did not know strikethrough and highlights.</summary>
    [Test]
    [Arguments("Was ~~old~~.")]
    [Arguments("Is ==new==.")]
    public async Task LiteralMarksAreSyncedButOutdated(string text)
    {
        Write(Ala, text + "\n");
        var id = Import(Ala);
        File.WriteAllBytes(Fixture.DataFile(id, "content.rtf"), TestParts.Writer.Append(null, null, [new PlainParagraph(text, false)]));
        await Assert.That(Read(id).PlainText).IsEqualTo(text);

        await Assert.That((Status(id).State, Status(id).IsOutdated)).IsEqualTo((LinkState.Synced, true));
        Sync.Pull(Opened, Store, id, OtherSideChanges.Protect);
        await Assert.That((Status(id).State, Status(id).IsOutdated)).IsEqualTo((LinkState.Synced, false));
    }

    /// <summary>A document from a server version that showed all syntax literally.</summary>
    [Test]
    public async Task LiteralDocumentIsSyncedButOutdated()
    {
        var id = ImportAll().Ala;
        var (rtf, _) = TestParts.Writer.FromMarkdown(Store.Read(Ala).Body, null, StyleSheet.Empty);
        File.WriteAllBytes(Fixture.DataFile(id, "content.rtf"), rtf);
        File.Delete(Fixture.DataFile(id, "content.styles"));
        await Assert.That(Read(id).PlainText).Contains("> [!warning]- Beware of [[Borys|old Borys]]");

        await Assert.That((Status(id).State, Status(id).IsOutdated)).IsEqualTo((LinkState.Synced, true));
        Sync.Pull(Opened, Store, id, OtherSideChanges.Protect);
        await Assert.That(Status(id).IsOutdated).IsFalse();
    }
}