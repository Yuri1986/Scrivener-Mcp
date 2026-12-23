using System.Text;
using System.Xml.Linq;
using Scrivener.Core;
using Scrivener.Core.Configuration;
using Scrivener.Core.IO;
using Scrivener.Core.Project;
using Scrivener.Core.Writing;
using Scrivener.Tests.Infrastructure;
using Scrivener.Wiki;

namespace Scrivener.Tests.Wiki;

public sealed class WikiExchangeTests : IDisposable
{
    private const string Ala = "Postacie/Ala.md";

    private readonly TestProject files = new();
    private readonly string root;
    private readonly ProjectWriter writer;
    private readonly WikiExchange exchange;
    private readonly ScrivenerProject project;
    private readonly FileWikiStore store;

    public WikiExchangeTests()
    {
        root = Path.Combine(files.Root, "Wiki żółta");
        var source = Path.Combine(TestProject.FixturesDirectory, "wiki", "markdown");
        foreach (var file in Directory.EnumerateFiles(source, "*", SearchOption.AllDirectories))
        {
            var target = Path.Combine(root, Path.GetRelativePath(source, file));
            Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            File.Copy(file, target);
        }

        // Git nie przechowuje pustych katalogów dokumentów, a kontrola spójności je zgłasza.
        project = files.Open();
        foreach (var item in project.Items(includeTrash: true).Where(i => i.Parent is not null))
        {
            Directory.CreateDirectory(files.DataFile(item.Id, ""));
        }

        writer = Writer(new AtomicFileWriter());
        exchange = new WikiExchange(new ProjectEditor(writer, Options, TimeProvider.System), TimeProvider.System);
        store = new FileWikiStore(root);
    }

    private ServerOptions Options => new()
    {
        ProjectRoots = [files.Root], AllowWrites = true, BackupDirectory = Path.Combine(files.Root, "kopie"), WikiRoot = root,
    };

    public void Dispose() => files.Dispose();

    private ProjectWriter Writer(IFileWriter io) =>
        new(Options, new WritePolicy(Options, new ProjectAccess(Options, new FakeProcessDetector(false))), io);

    private string Article(string path) => Path.Combine([root, .. path.Split('/')]);

    private Dictionary<string, string> State() => new[] { files.DirectoryPath, root }
        .SelectMany(d => Directory.EnumerateFiles(d, "*", SearchOption.AllDirectories))
        .ToDictionary(f => f, f => Convert.ToBase64String(File.ReadAllBytes(f)));

    [Fact]
    public void Import_CreatesLinkedDocument_AndUndoRestoresBothSides()
    {
        var before = State();
        var result = exchange.Import(project, store, Ala, "Postacie");

        var item = project.Find(result.Id);
        Assert.Equal("Wiki/Postacie/Ala z Przystani", item.Path);
        Assert.False(item.IsInDraft);
        Assert.Equal(["Wiki", "Postacie"], result.CreatedFolders);
        Assert.Equal("Przewoźniczka: zna *każdy* nurt.", project.ReadSynopsis(item));
        Assert.Equal(["postać", "rzeka/przewoźnicy"], project.Definitions.KeywordsOf(item));
        Assert.Equal(Ala, project.Definitions.WikiPath(item));
        Assert.Contains("[Borysem](Borys.md)", project.ReadContent(item).PlainText, StringComparison.Ordinal);
        Assert.Contains("Pływa **żółtą łodzią**", project.ReadContent(item).ToMarkdown(), StringComparison.Ordinal);
        Assert.Empty(IntegrityCheck.Run(project));

        var article = store.Read(Ala);
        Assert.Equal((project.Identifier, item.Id), (article.Link!.Project, article.Link.DocumentId));
        Assert.Equal(article.SyncHash, article.Link.SyncHash);

        writer.UndoLast(project);
        Assert.Equal(before, State());
    }

    /// <summary>Powiązanie zmienia w pliku tylko własny blok, a jego usunięcie przywraca oryginał co do bajtu.</summary>
    [Theory]
    [InlineData("markdown")]
    [InlineData("wikilinks")]
    public void Link_ChangesOnlyItsBlock(string dialect)
    {
        var fixtures = new FileWikiStore(Path.Combine(TestProject.FixturesDirectory, "wiki", dialect));
        foreach (var article in fixtures.List().Select(fixtures.Read).Where(a => a.FrontMatterError is null))
        {
            var original = article.WithoutLink();
            var linked = original.WithLink("p", TestProject.Scene1, DateTimeOffset.UnixEpoch);
            var again = linked.WithLink("p", TestProject.Scene2, DateTimeOffset.UnixEpoch);

            Assert.Equal(original.ToBytes(), linked.WithoutLink().ToBytes());
            Assert.Equal(original.ToBytes(), again.WithoutLink().ToBytes());
            Assert.Equal(original.SyncHash, again.SyncHash);
            Assert.Equal(TestProject.Scene2, again.Link!.DocumentId);
        }
    }

    [Theory]
    [InlineData("{title: Ala}\n")]
    [InlineData("title: Ala\nscrivener: {uuid: a,\n  project: b}\nsummary: x\n... \n")]
    [InlineData("scrivener:\n  uuid: a\n# komentarz\n  project: b\ntitle: Ala\n")]
    public void UnusualFrontMatter_IsKeptOrRefused(string yaml)
    {
        var article = WikiArticle.Parse("A.md", Encoding.UTF8.GetBytes($"---\n{yaml}---\ntreść\n"));
        try
        {
            var linked = article.WithLink("p", TestProject.Scene1, DateTimeOffset.UnixEpoch);
            Assert.Equal((article.Title, article.Summary, article.Body), (linked.Title, linked.Summary, linked.Body));
        }
        catch (ScrivenerException e)
        {
            Assert.Contains("ont-matter", e.Message, StringComparison.Ordinal);
        }
    }

    [Fact]
    public void Import_RefusesLinkedForeignAndBrokenArticles()
    {
        exchange.Import(project, store, Ala, null);
        var before = State();

        Refused("już powiązany", () => exchange.Import(project, store, Ala, null));
        Refused("innym projektem", () => exchange.Import(project, store, "Postacie/Borys", null));
        Refused("nieczytelny", () => exchange.Import(project, store, "Zepsuty", null));
        Refused("Nie ma artykułu", () => exchange.Import(project, store, "Nikt", null));
        Assert.Equal(before, State());
    }

    [Theory]
    [InlineData("Pusty")]
    [InlineData("Linie poziome")]
    [InlineData("Miejsca/Gród Żmijowy")]
    public void Import_HandlesUnusualArticles(string path)
    {
        var before = File.ReadAllBytes(Article(path + ".md"));
        var result = exchange.Import(project, store, path, null);

        Assert.Equal(path.Split('/')[^1], project.Find(result.Id).Title);
        exchange.Unlink(project, store, result.Id);
        Assert.Equal(before, File.ReadAllBytes(Article(path + ".md")));
        Assert.Null(project.Definitions.WikiPath(project.Find(result.Id)));
    }

    [Fact]
    public void Export_CreatesArticle_AndUndoRemovesIt()
    {
        var item = project.Find("Nowy dokument ą");
        var before = State();

        var result = exchange.Export(project, store, item.Id, "Nowe/Podfolder/Strona ż");

        Assert.Equal("Nowe/Podfolder/Strona ż.md", result.WikiPath);
        var article = store.Read(result.WikiPath);
        Assert.Equal(item.Title, article.Title);
        Assert.Equal(project.ReadContent(item).ToMarkdown(), article.Body.Trim());
        Assert.Equal(article.SyncHash, article.Link!.SyncHash);
        Assert.Equal(result.WikiPath, project.Definitions.WikiPath(project.Find(item.Id)));
        Refused("już powiązany", () => exchange.Export(project, store, item.Id, "Inna"));

        writer.UndoLast(project);
        Assert.Equal(before, State());
    }

    [Fact]
    public void Export_WritesMetadataAsValidYaml()
    {
        var item = project.Find("Miejsce: Gród Żmijowy");
        var editor = new ProjectEditor(writer, Options, TimeProvider.System);
        editor.SetSynopsis(project, item.Id, "\"Cudzysłów\": #nie komentarz\n- druga linia");
        editor.AddKeywords(project, item.Id, ["yes", "a: b", "zwykły keyword", "12"]);

        var article = store.Read(exchange.Export(project, store, item.Id, null).WikiPath);

        Assert.Equal("Miejsce- Gród Żmijowy.md", article.Path);
        Assert.Equal("Miejsce: Gród Żmijowy", article.Title);
        Assert.Equal("\"Cudzysłów\": #nie komentarz\n- druga linia", article.Summary);
        Assert.Equal(project.Definitions.KeywordsOf(project.Find(item.Id)), article.Tags);
    }

    [Fact]
    public void Export_RefusesDraftTrashAndExistingFiles()
    {
        var before = State();

        Refused("proza nie trafia do wiki", () => exchange.Export(project, store, TestProject.Scene1, "Scena"));
        Refused("proza nie trafia do wiki", () => exchange.Export(project, store, "Szkic", "Scena"));
        Refused("folder główny", () => exchange.Export(project, store, "Badania", "Badania"));
        Refused("folder główny", () => exchange.Export(project, store, "Do usunięcia", "Kosz"));
        Refused("już istnieje", () => exchange.Export(project, store, "Nowy dokument ą", Ala));
        foreach (var path in new[] { "../poza", ".narzedzie/x", "C:/x", "a/CON", "a?", "a./x" })
        {
            Assert.Throws<ScrivenerException>(() => exchange.Export(project, store, "Nowy dokument ą", path));
        }

        Assert.Equal(before, State());
    }

    /// <summary>Nawet gdyby narzędzie się pomyliło, polityka nie wypuści manuskryptu i nie pozwoli zmienić treści artykułu.</summary>
    [Theory]
    [InlineData(WriteOperation.ExportToWiki, TestProject.Scene1, "Nowy.md", "treść", "spoza manuskryptu")]
    [InlineData(WriteOperation.ExportToWiki, null, Ala, "treść", "nie może tak zmienić")]
    [InlineData(WriteOperation.ImportFromWiki, null, Ala, "inna treść", "nie może tak zmienić")]
    [InlineData(WriteOperation.UnlinkFromWiki, null, Ala, null, "nie usuwa artykułów")]
    [InlineData(WriteOperation.SetSynopsis, null, "Nowy.md", "treść", "nie może tak zmienić")]
    [InlineData(WriteOperation.CreatePage, null, "Nowy.md", "treść", "nie może tak zmienić")]
    [InlineData(WriteOperation.ExportToWiki, null, "../poza.md", "treść", "Niedozwolona ścieżka")]
    public void Policy_ProtectsWiki(WriteOperation operation, string? document, string path, string? content, string expected)
    {
        var before = State();
        var id = document ?? project.Find("Nowy dokument ą").Id;

        Refused(expected, () => writer.Apply(project, new ChangeRequest("test", operation, id, "", "", null, null), plan =>
            plan.Write(WikiPaths.Prefix + path, content is null ? null : Encoding.UTF8.GetBytes(content))));
        Assert.Equal(before, State());
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(5)]
    public void FailedWrite_RestoresBothSides(int failingWrite)
    {
        var before = State();
        var broken = new WikiExchange(new ProjectEditor(Writer(new FailingWriter(failingWrite)), Options, TimeProvider.System), TimeProvider.System);

        Refused("wycofany", () => broken.Import(project, store, Ala, null));
        Assert.Equal(before, State());
    }

    [Fact]
    public void Undo_RefusesWhenArticleChangedLater()
    {
        exchange.Import(project, store, Ala, null);
        File.AppendAllText(Article(Ala), "dopisek autora\n");
        var before = State();

        Refused("zmienił się po tej zmianie", () => writer.UndoLast(project));
        Assert.Equal(before, State());
    }

    [Fact]
    public void Unlink_WorksWithoutArticle()
    {
        var result = exchange.Import(project, store, Ala, null);
        File.Delete(Article(Ala));

        exchange.Unlink(project, store, result.Id);

        Assert.Null(project.Definitions.WikiPath(project.Find(result.Id)));
        Assert.Single(XDocument.Load(files.ScrivxPath).Descendants("MetaDataField"), f => (string?)f.Attribute("ID") == "wikipath");
        Refused("nie jest powiązany", () => exchange.Unlink(project, store, result.Id));
    }

    [Fact]
    public void BackupsInsideWiki_AreRefused()
    {
        var options = new ServerOptions { ProjectRoots = [files.Root], AllowWrites = true, WikiRoot = root, BackupDirectory = Path.Combine(root, "kopie") };
        var inside = new ProjectWriter(
            options, new WritePolicy(options, new ProjectAccess(options, new FakeProcessDetector(false))), new AtomicFileWriter());

        Refused("BackupDirectory", () => inside.UndoLast(project));
    }

    private static void Refused(string expected, Action action) =>
        Assert.Contains(expected, Assert.Throws<ScrivenerException>(action).Message, StringComparison.Ordinal);

    private sealed class FailingWriter(int failingWrite) : IFileWriter
    {
        private readonly AtomicFileWriter inner = new();
        private int count;

        public void Write(string path, byte[] content)
        {
            if (++count == failingWrite)
            {
                throw new IOException("brak miejsca");
            }

            inner.Write(path, content);
        }

        public void Delete(string path) => inner.Delete(path);
    }
}
