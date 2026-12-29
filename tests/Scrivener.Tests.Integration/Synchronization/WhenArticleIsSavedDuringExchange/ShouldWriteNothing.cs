using Scrivener.Tests.Common.Storage.Services;
using Scrivener.Tests.Integration.Exchange;
using Scrivener.Wiki.Storage.Abstractions;
using Scrivener.Wiki.Synchronization.Models;

namespace Scrivener.Tests.Integration.Synchronization.WhenArticleIsSavedDuringExchange;

/// <summary>
/// The author saves the article after the server has read it and before the server writes.
/// What the server would write was made from the older file, so it writes nothing, and the author's lines stay.
/// </summary>
public sealed class ShouldWriteNothing : WikiExchangeTestBase
{
    private const string Refusal = "was saved in the wiki while the server was working on it. Nothing was written";

    private IWikiStore Busy => new BusyWikiStore(Store, Ala, Article(Ala));

    [Test]
    public async Task Push()
    {
        var id = await Imported();
        await EditDocument(id, "Drugi wiersz", "Corrected line");

        await Refused(Refusal, () => Sync.Push(Opened, Busy, id, PushStep.Write, OtherSideChanges.Protect));

        await AuthorsLinesStay();
    }

    [Test]
    public async Task Pull()
    {
        var id = await Imported();
        await EditArticle("Drugi wiersz", "Corrected line");

        await Refused(Refusal, () => Sync.Pull(Opened, Busy, id, OtherSideChanges.Protect));

        await AuthorsLinesStay();
    }

    [Test]
    public async Task Import()
    {
        var before = FolderStateOfProject();

        await Refused(Refusal, () => Exchange.Import(Opened, Busy, Ala, null));

        await AuthorsLinesStay();
        await Assert.That(FolderStateOfProject()).IsEquivalentTo(before);
    }

    [Test]
    public async Task Unlink()
    {
        var id = await Imported();

        await Refused(Refusal, () => Exchange.Unlink(Opened, Busy, id));

        await AuthorsLinesStay();
        await Assert.That(State(id)).IsEqualTo(LinkState.Pull);
    }

    private async Task AuthorsLinesStay() => await Assert.That(File.ReadAllText(Article(Ala))).EndsWith(BusyWikiStore.Added);

    private Dictionary<string, string> FolderStateOfProject() => Scrivener.Tests.Common.IO.Services.FolderState.Of(Fixture.DirectoryPath);
}