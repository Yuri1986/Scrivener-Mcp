using Scrivener.Core.Common.Exceptions;
using Scrivener.Tests.Common.Project.Services;

namespace Scrivener.Tests.Integration.Exchange.WhenExportingDocument;

public sealed class ForProjectFromScrivener : WikiExchangeTestBase
{
    [Fact]
    public void CreatesArticle_AndUndoRemovesIt()
    {
        var item = Opened.Find("Nowy dokument ą");
        var before = State();

        var result = Exchange.Export(Opened, Store, item.Id, "New/Subfolder/Page ż");

        Assert.Equal("New/Subfolder/Page ż.md", result.WikiPath);
        var article = Store.Read(result.WikiPath);
        Assert.Equal(item.Title, article.Title);
        Assert.Equal(Opened.ReadContent(item).ToMarkdown(), article.Body.Trim());
        Assert.Equal(article.SyncHash, article.Link!.SyncHash);
        Assert.Equal(result.WikiPath, Opened.Definitions.WikiPath(Opened.Find(item.Id)));
        Refused("already linked", () => Exchange.Export(Opened, Store, item.Id, "Other"));

        Writer.UndoLast(Opened);
        Assert.Equal(before, State());
    }

    [Fact]
    public void WritesMetadataAsValidYaml()
    {
        var item = Opened.Find("Miejsce: Gród Żmijowy");
        var editor = Editor;
        editor.SetSynopsis(Opened, item.Id, "\"Quotes ł\": #not a comment\n- second line");
        editor.AddKeywords(Opened, item.Id, ["yes", "a: b", "plain keyword ł", "12"]);

        var article = Store.Read(Exchange.Export(Opened, Store, item.Id, null).WikiPath);

        Assert.Equal("Miejsce- Gród Żmijowy.md", article.Path);
        Assert.Equal("Miejsce: Gród Żmijowy", article.Title);
        Assert.Equal("\"Quotes ł\": #not a comment\n- second line", article.Summary);
        Assert.Equal(Opened.Definitions.KeywordsOf(Opened.Find(item.Id)), article.Tags);
    }

    [Fact]
    public void RefusesDraftTrashAndExistingFiles()
    {
        var before = State();

        Refused("prose does not go to the wiki", () => Exchange.Export(Opened, Store, TestProject.Scene1, "Scena"));
        Refused("prose does not go to the wiki", () => Exchange.Export(Opened, Store, "Szkic", "Scena"));
        Refused("main folder", () => Exchange.Export(Opened, Store, "Badania", "Badania"));
        Refused("main folder", () => Exchange.Export(Opened, Store, "Do usunięcia", "Trash"));
        Refused("already exists", () => Exchange.Export(Opened, Store, "Nowy dokument ą", Ala));
        foreach (var path in new[] { "../outside", ".tool/x", "C:/x", "a/CON", "a?", "a./x" })
        {
            Assert.Throws<ScrivenerException>(() => Exchange.Export(Opened, Store, "Nowy dokument ą", path));
        }

        Assert.Equal(before, State());
    }
}