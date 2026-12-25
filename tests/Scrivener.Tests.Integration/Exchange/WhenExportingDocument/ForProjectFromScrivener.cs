using Scrivener.Core.Common.Exceptions;
using Scrivener.Tests.Common.Project.Services;

using TUnit.Assertions.Enums;

namespace Scrivener.Tests.Integration.Exchange.WhenExportingDocument;

public sealed class ForProjectFromScrivener : WikiExchangeTestBase
{
    [Test]
    public async Task CreatesArticle_AndUndoRemovesIt()
    {
        var item = Opened.Find("Nowy dokument ą");
        var before = State();

        var result = Exchange.Export(Opened, Store, item.Id, "New/Subfolder/Page ż");

        await Assert.That(result.WikiPath).IsEqualTo("New/Subfolder/Page ż.md");
        var article = Store.Read(result.WikiPath);
        await Assert.That(article.Title).IsEqualTo(item.Title);
        await Assert.That(article.Body.Trim()).IsEqualTo(Opened.ReadContent(item).ToMarkdown());
        await Assert.That(article.Link!.SyncHash).IsEqualTo(article.SyncHash);
        await Assert.That(Opened.Definitions.WikiPath(Opened.Find(item.Id))).IsEqualTo(result.WikiPath);
        await Refused("already linked", () => Exchange.Export(Opened, Store, item.Id, "Other"));

        Writer.UndoLast(Opened);
        await Assert.That(State()).IsEquivalentTo(before);
    }

    [Test]
    public async Task WritesMetadataAsValidYaml()
    {
        var item = Opened.Find("Miejsce: Gród Żmijowy");
        var editor = Editor;
        editor.SetSynopsis(Opened, item.Id, "\"Quotes ł\": #not a comment\n- second line");
        editor.AddKeywords(Opened, item.Id, ["yes", "a: b", "plain keyword ł", "12"]);

        var article = Store.Read(Exchange.Export(Opened, Store, item.Id, null).WikiPath);

        await Assert.That(article.Path).IsEqualTo("Miejsce- Gród Żmijowy.md");
        await Assert.That(article.Title).IsEqualTo("Miejsce: Gród Żmijowy");
        await Assert.That(article.Summary).IsEqualTo("\"Quotes ł\": #not a comment\n- second line");
        await Assert.That(article.Tags).IsEquivalentTo(Opened.Definitions.KeywordsOf(Opened.Find(item.Id)), CollectionOrdering.Matching);
    }

    [Test]
    public async Task RefusesDraftTrashAndExistingFiles()
    {
        var before = State();

        await Refused("prose does not go to the wiki", () => Exchange.Export(Opened, Store, TestProject.Scene1, "Scena"));
        await Refused("prose does not go to the wiki", () => Exchange.Export(Opened, Store, "Szkic", "Scena"));
        await Refused("main folder", () => Exchange.Export(Opened, Store, "Badania", "Badania"));
        await Refused("main folder", () => Exchange.Export(Opened, Store, "Do usunięcia", "Trash"));
        await Refused("already exists", () => Exchange.Export(Opened, Store, "Nowy dokument ą", Ala));
        foreach (var path in new[] { "../outside", ".tool/x", "C:/x", "a/CON", "a?", "a./x" })
        {
            Assert.Throws<ScrivenerException>(() => Exchange.Export(Opened, Store, "Nowy dokument ą", path));
        }

        await Assert.That(State()).IsEquivalentTo(before);
    }
}