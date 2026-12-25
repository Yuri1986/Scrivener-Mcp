namespace Scrivener.Tests.Integration.Exchange.WhenExportingDocument;

public sealed class ShouldWriteWikiLinks : ArticleViewTestBase
{
    [Test]
    public async Task ForLinksToImportedArticles()
    {
        var (ala, borys, _) = ImportAll();
        var note = Opened.Find("Miejsce: Gród Żmijowy");
        Edit(note.Id, _ => $"See [Borys](scrivlnk://{borys}) and [her ą](scrivlnk://{ala}).");

        Exchange.Export(Opened, Store, note.Id, "Notes/Gród");

        await Assert.That(Store.Read("Notes/Gród.md").Unlinked).EndsWith("\n\nSee [[Borys]] and [[Ala|her ą]].\n");
    }
}