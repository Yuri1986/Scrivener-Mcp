using Scrivener.Core.Rtf.Models;
using Scrivener.Tests.Common.Composition.Services;
using Scrivener.Tests.Integration.Exchange;
using Scrivener.Wiki.Synchronization.Models;

namespace Scrivener.Tests.Integration.Synchronization.WhenReadingLinkStatus;

public sealed class ForOutdatedDocument : ArticleViewTestBase
{
    /// <summary>An article imported later becomes clickable after a refresh and does not look like a change by the author.</summary>
    [Fact]
    public void LaterImportMakesItOutdated_AndPullRefreshesIt()
    {
        var id = Import(Ala);
        Assert.Contains("with [[Borys]] to", Read(id).PlainText, StringComparison.Ordinal);
        Assert.False(Status(id).IsOutdated);
        var article = Store.Read(Ala).Unlinked;

        Import("Postacie/Borys.md");
        Assert.Equal((LinkState.Synced, true), (Status(id).State, Status(id).IsOutdated));
        // Without a refresh, a change of another paragraph does not rewrite the links.
        Edit(id, text => text.Replace("No title ł", "Another", StringComparison.Ordinal));
        Assert.Equal(LinkState.Push, Status(id).State);
        Sync.Push(Opened, Store, id, PushStep.Write, OtherSideChanges.Protect);
        Assert.Equal(article.Replace("No title ł", "Another", StringComparison.Ordinal), Store.Read(Ala).Unlinked);

        Assert.Contains("refreshed", Sync.Pull(Opened, Store, id, OtherSideChanges.Protect).Outcome, StringComparison.Ordinal);
        Assert.Contains("with Borys to", Read(id).PlainText, StringComparison.Ordinal);
        Assert.Equal((LinkState.Synced, false), (Status(id).State, Status(id).IsOutdated));
        Writer.UndoLast(Opened);
        Assert.True(Status(id).IsOutdated);
    }

    /// <summary>A document from a server version that showed all syntax literally.</summary>
    [Fact]
    public void LiteralDocumentIsSyncedButOutdated()
    {
        var id = ImportAll().Ala;
        var (rtf, _) = TestParts.Writer.FromMarkdown(Store.Read(Ala).Body, null, StyleSheet.Empty);
        File.WriteAllBytes(Fixture.DataFile(id, "content.rtf"), rtf);
        File.Delete(Fixture.DataFile(id, "content.styles"));
        Assert.Contains("> [!warning]- Beware of [[Borys|old Borys]]", Read(id).PlainText, StringComparison.Ordinal);

        Assert.Equal((LinkState.Synced, true), (Status(id).State, Status(id).IsOutdated));
        Sync.Pull(Opened, Store, id, OtherSideChanges.Protect);
        Assert.False(Status(id).IsOutdated);
    }
}