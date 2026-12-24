using System.Text;
using System.Xml.Linq;
using Scrivener.Core;
using Scrivener.Core.Configuration;
using Scrivener.Core.IO;
using Scrivener.Core.Project;
using Scrivener.Core.Writing;
using Scrivener.Mcp.Hosting;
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
        root = Path.Combine(files.Root, "Wiki ż");
        var source = Path.Combine(TestProject.FixturesDirectory, "wiki", "markdown");
        foreach (var file in Directory.EnumerateFiles(source, "*", SearchOption.AllDirectories))
        {
            var target = Path.Combine(root, Path.GetRelativePath(source, file));
            Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            File.Copy(file, target);
        }

        // Git does not store the empty directories of documents, and the integrity check reports them.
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
        ProjectRoots = [files.Root], AllowWrites = true, BackupDirectory = Path.Combine(files.Root, "backups"), WikiRoot = root,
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

    /// <summary>A link changes only its own block in the file, and removing it restores the original byte for byte.</summary>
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
    [InlineData("scrivener:\n  uuid: a\n# comment\n  project: b\ntitle: Ala\n")]
    public void UnusualFrontMatter_IsKeptOrRefused(string yaml)
    {
        var article = WikiArticle.Parse("A.md", Encoding.UTF8.GetBytes($"---\n{yaml}---\ncontent ż\n"));
        try
        {
            var linked = article.WithLink("p", TestProject.Scene1, DateTimeOffset.UnixEpoch);
            Assert.Equal((article.Title, article.Summary, article.Body), (linked.Title, linked.Summary, linked.Body));
        }
        catch (ScrivenerException e)
        {
            Assert.Contains("ront matter", e.Message, StringComparison.Ordinal);
        }
    }

    [Fact]
    public void Import_RefusesLinkedForeignAndBrokenArticles()
    {
        exchange.Import(project, store, Ala, null);
        var before = State();

        Refused("already linked", () => exchange.Import(project, store, Ala, null));
        Refused("another project", () => exchange.Import(project, store, "Postacie/Borys", null));
        Refused("unreadable", () => exchange.Import(project, store, "Broken", null));
        Refused("There is no article", () => exchange.Import(project, store, "Nobody", null));
        Assert.Equal(before, State());
    }

    [Theory]
    [InlineData("Empty")]
    [InlineData("Horizontal rules")]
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

        var result = exchange.Export(project, store, item.Id, "New/Subfolder/Page ż");

        Assert.Equal("New/Subfolder/Page ż.md", result.WikiPath);
        var article = store.Read(result.WikiPath);
        Assert.Equal(item.Title, article.Title);
        Assert.Equal(project.ReadContent(item).ToMarkdown(), article.Body.Trim());
        Assert.Equal(article.SyncHash, article.Link!.SyncHash);
        Assert.Equal(result.WikiPath, project.Definitions.WikiPath(project.Find(item.Id)));
        Refused("already linked", () => exchange.Export(project, store, item.Id, "Other"));

        writer.UndoLast(project);
        Assert.Equal(before, State());
    }

    [Fact]
    public void Export_WritesMetadataAsValidYaml()
    {
        var item = project.Find("Miejsce: Gród Żmijowy");
        var editor = new ProjectEditor(writer, Options, TimeProvider.System);
        editor.SetSynopsis(project, item.Id, "\"Quotes ł\": #not a comment\n- second line");
        editor.AddKeywords(project, item.Id, ["yes", "a: b", "plain keyword ł", "12"]);

        var article = store.Read(exchange.Export(project, store, item.Id, null).WikiPath);

        Assert.Equal("Miejsce- Gród Żmijowy.md", article.Path);
        Assert.Equal("Miejsce: Gród Żmijowy", article.Title);
        Assert.Equal("\"Quotes ł\": #not a comment\n- second line", article.Summary);
        Assert.Equal(project.Definitions.KeywordsOf(project.Find(item.Id)), article.Tags);
    }

    [Fact]
    public void Export_RefusesDraftTrashAndExistingFiles()
    {
        var before = State();

        Refused("prose does not go to the wiki", () => exchange.Export(project, store, TestProject.Scene1, "Scena"));
        Refused("prose does not go to the wiki", () => exchange.Export(project, store, "Szkic", "Scena"));
        Refused("main folder", () => exchange.Export(project, store, "Badania", "Badania"));
        Refused("main folder", () => exchange.Export(project, store, "Do usunięcia", "Trash"));
        Refused("already exists", () => exchange.Export(project, store, "Nowy dokument ą", Ala));
        foreach (var path in new[] { "../outside", ".tool/x", "C:/x", "a/CON", "a?", "a./x" })
        {
            Assert.Throws<ScrivenerException>(() => exchange.Export(project, store, "Nowy dokument ą", path));
        }

        Assert.Equal(before, State());
    }

    /// <summary>Even if a tool made a mistake, the policy does not let the manuscript out or allow changing an article's content.</summary>
    [Theory]
    [InlineData(WriteOperation.ExportToWiki, TestProject.Scene1, "New.md", "content ść", "outside the manuscript")]
    [InlineData(WriteOperation.ExportToWiki, null, Ala, "content ść", "may not change the article")]
    [InlineData(WriteOperation.ImportFromWiki, null, Ala, "other content", "may not change the article")]
    [InlineData(WriteOperation.UnlinkFromWiki, null, Ala, null, "does not delete wiki articles")]
    [InlineData(WriteOperation.SetSynopsis, null, "New.md", "content ść", "may not change the article")]
    [InlineData(WriteOperation.CreatePage, null, "New.md", "content ść", "may not change the article")]
    [InlineData(WriteOperation.ExportToWiki, null, "../outside.md", "content ść", "path not allowed")]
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

        Refused("rolled back", () => broken.Import(project, store, Ala, null));
        Assert.Equal(before, State());
    }

    [Fact]
    public void Undo_RefusesWhenArticleChangedLater()
    {
        exchange.Import(project, store, Ala, null);
        File.AppendAllText(Article(Ala), "the author's addition\n");
        var before = State();

        Refused("has changed since that change", () => writer.UndoLast(project));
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
        Refused("is not linked", () => exchange.Unlink(project, store, result.Id));
    }

    [Fact]
    public void BackupsInsideWiki_AreRefused()
    {
        var options = new ServerOptions { ProjectRoots = [files.Root], AllowWrites = true, WikiRoot = root, BackupDirectory = Path.Combine(root, "backups") };
        var inside = new ProjectWriter(
            options, new WritePolicy(options, new ProjectAccess(options, new FakeProcessDetector(false))), new AtomicFileWriter());

        Refused("BackupDirectory", () => inside.UndoLast(project));
    }

    private WikiSync Sync => new(new ProjectEditor(writer, Options, TimeProvider.System), TimeProvider.System);

    private string Imported()
    {
        var id = exchange.Import(project, store, Ala, null).Id;
        Assert.Equal(LinkState.Synced, State(id));
        return id;
    }

    private LinkState State(string id) => Assert.Single(Sync.Status(project, store, id, null)).State;

    /// <summary>An edit by the author in Scrivener, bypassing the server.</summary>
    private void EditDocument(string id, string old, string changed)
    {
        var path = files.DataFile(id, "content.rtf");
        var rtf = File.ReadAllText(path, Encoding.Latin1);
        Assert.Contains(old, rtf, StringComparison.Ordinal);
        File.WriteAllText(path, rtf.Replace(old, changed, StringComparison.Ordinal), Encoding.Latin1);
    }

    private void EditArticle(string old, string changed)
    {
        var text = File.ReadAllText(Article(Ala));
        Assert.Contains(old, text, StringComparison.Ordinal);
        File.WriteAllText(Article(Ala), text.Replace(old, changed, StringComparison.Ordinal));
    }

    [Fact]
    public void Pull_UpdatesDocument_AndUndoRestoresBothSides()
    {
        var id = Imported();
        EditArticle("Twardy podział wiersza.", "Changed in the wiki: źdźbło.");
        EditArticle("[postać, rzeka/przewoźnicy]", "[postać, new łódź]");
        EditArticle("zna *każdy* nurt", "zna *almost każdy* nurt");
        Assert.Equal(LinkState.Pull, State(id));
        var before = State();

        var result = Sync.Pull(project, store, id, force: false);

        var item = project.Find(id);
        Assert.Contains("+ Changed in the wiki: źdźbło.", result.Difference, StringComparison.Ordinal);
        Assert.Contains("Changed in the wiki: źdźbło.", project.ReadContent(item).PlainText, StringComparison.Ordinal);
        Assert.Equal("Przewoźniczka: zna *almost każdy* nurt.", project.ReadSynopsis(item));
        Assert.Equal(["postać", "new łódź"], project.Definitions.KeywordsOf(item));
        Assert.Equal(LinkState.Synced, State(id));
        Assert.Empty(IntegrityCheck.Run(project));

        writer.UndoLast(project);
        Assert.Equal(before, State());
        Assert.Equal(LinkState.Pull, State(id));
    }

    [Fact]
    public void Push_ShowsPreviewThenChangesOnlyEditedParagraph()
    {
        var id = Imported();
        var original = store.Read(Ala).Unlinked;
        EditDocument(id, "Drugi wiersz", "Corrected line");
        Assert.Equal(LinkState.Push, State(id));
        var before = State();

        var preview = Sync.Push(project, store, id, confirm: false, force: false);
        Assert.Contains("nothing was written", preview.Outcome, StringComparison.Ordinal);
        Assert.Contains("[-Drugi wiersz-]{+Corrected line+}", preview.Difference, StringComparison.Ordinal);
        Assert.Equal(before, State());

        var saved = Sync.Push(project, store, id, confirm: true, force: false);
        Assert.Equal(preview.Difference, saved.Difference);
        // The rest of the file, with its hard line break and asterisks, stays character for character; the corrected paragraph loses its trailing spaces.
        Assert.Equal(original.Replace("Drugi wiersz tego samego akapitu.  ", "Corrected line tego samego akapitu.", StringComparison.Ordinal), store.Read(Ala).Unlinked);
        Assert.Equal(LinkState.Synced, State(id));

        writer.UndoLast(project);
        Assert.Equal(before, State());
    }

    [Fact]
    public void Push_ChangesOnlyEditedFields()
    {
        var id = Imported();
        var original = store.Read(Ala).Unlinked;
        var editor = new ProjectEditor(writer, Options, TimeProvider.System);
        editor.SetSynopsis(project, id, "New: synopsis");
        editor.RemoveKeywords(project, id, ["postać"]);

        Sync.Push(project, store, id, confirm: true, force: false);

        var article = store.Read(Ala);
        Assert.Equal(("New: synopsis", "Ala z Przystani"), (article.Summary, article.Title));
        Assert.Equal(["rzeka/przewoźnicy"], article.Tags);
        Assert.Contains("# komentarz użytkownika\naliases:\n  - Alka\nrok: 0123\n", article.Unlinked, StringComparison.Ordinal);
        Assert.Equal(original[original.IndexOf("---\n#", StringComparison.Ordinal)..], article.Body.Insert(0, "---\n"));
        Assert.Equal(LinkState.Synced, State(id));
    }

    [Fact]
    public void OppositeDirection_RequiresForce()
    {
        var id = Imported();
        EditDocument(id, "Drugi wiersz", "Another line");
        Refused("push_to_wiki", () => Sync.Pull(project, store, id, force: false));
        Sync.Pull(project, store, id, force: true);
        Assert.Contains("Drugi wiersz", project.ReadContent(project.Find(id)).PlainText, StringComparison.Ordinal);

        EditArticle("Drugi wiersz", "Line from the wiki");
        Refused("pull_from_wiki", () => Sync.Push(project, store, id, confirm: true, force: false));
        Sync.Push(project, store, id, confirm: true, force: true);
        Assert.Contains("Drugi wiersz", store.Read(Ala).Body, StringComparison.Ordinal);
        Assert.Equal(LinkState.Synced, State(id));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Conflict_OverwritesNothingUntilForced(bool keepWiki)
    {
        var id = Imported();
        EditDocument(id, "Drugi wiersz", "Line from Scrivener");
        EditArticle("Drugi wiersz", "Line from the wiki");
        Assert.Equal(LinkState.Conflict, State(id));
        var before = State();

        Sync.Push(project, store, id, confirm: false, force: false);
        Assert.Equal(before, State());

        var result = Sync.Pull(project, store, id, force: false);
        Assert.Contains("CONFLICT", result.Outcome, StringComparison.Ordinal);
        Assert.Contains("wiki", result.Difference, StringComparison.Ordinal);
        Assert.Contains("Scrivener", result.Difference, StringComparison.Ordinal);
        var after = State();
        var copy = Assert.Single(after.Keys.Except(before.Keys));
        Assert.Matches(@"Ala\.conflict-\d{8}-\d{6}\.md$", copy);
        Assert.Contains("Line from Scrivener", File.ReadAllText(copy), StringComparison.Ordinal);
        Assert.DoesNotContain("scrivener:", File.ReadAllText(copy), StringComparison.Ordinal);
        after.Remove(copy);
        Assert.Equal(before, after);

        // A second attempt does not multiply the copies.
        Sync.Push(project, store, id, confirm: true, force: false);
        Assert.Equal(before.Count + 1, State().Count);

        if (keepWiki)
        {
            Sync.Pull(project, store, id, force: true);
        }
        else
        {
            Sync.Push(project, store, id, confirm: true, force: true);
        }

        var expected = keepWiki ? "Line from the wiki" : "Line from Scrivener";
        Assert.Contains(expected, store.Read(Ala).Body, StringComparison.Ordinal);
        Assert.Contains(expected, project.ReadContent(project.Find(id)).PlainText, StringComparison.Ordinal);
        Assert.Equal(LinkState.Synced, State(id));
    }

    [Fact]
    public void Reminder_FollowsTheStateOfThePair()
    {
        var reminder = new WikiReminder(new WikiSession(Microsoft.Extensions.Options.Options.Create(Options)), Sync);
        Assert.Null(reminder.Pending(project));
        var id = Imported();
        Assert.Null(reminder.For(project, id));
        Assert.Null(reminder.Pending(project));
        Assert.Null(reminder.For(project, TestProject.Scene1));

        new ProjectEditor(writer, Options, TimeProvider.System).SetSynopsis(project, id, "New synopsis");
        Assert.Contains("push_to_wiki", reminder.For(project, id), StringComparison.Ordinal);
        Assert.Contains("to push to the wiki: 1", reminder.Pending(project), StringComparison.Ordinal);

        writer.UndoLast(project);
        EditArticle("Drugi wiersz", "Line from the wiki");
        Assert.Contains("pull_from_wiki", reminder.For(project, id), StringComparison.Ordinal);
        Assert.Contains("to pull from the wiki: 1", reminder.Pending(project), StringComparison.Ordinal);

        EditDocument(id, "Drugi wiersz", "Line from Scrivener");
        Assert.Contains("different changes", reminder.For(project, id), StringComparison.Ordinal);

        Directory.Delete(root, recursive: true);
        Assert.Contains("Could not check", reminder.For(project, id), StringComparison.Ordinal);
    }

    [Fact]
    public void Status_ReportsBrokenLinks()
    {
        var id = Imported();
        File.Move(Article(Ala), Article("Postacie/Alice.md"));

        var statuses = Sync.Status(project, store, null, null);

        Assert.All(statuses, s => Assert.Equal(LinkState.Broken, s.State));
        Assert.Equal([Ala, "Postacie/Alice.md"], statuses.Select(s => s.WikiPath));
        Refused("Broken link", () => Sync.Pull(project, store, id, force: true));
        Refused("is not linked", () => Sync.Status(project, store, null, "Empty"));
        Refused("is not linked", () => Sync.Pull(project, store, TestProject.Scene1, force: true));
    }

    /// <summary>A document moved to the manuscript becomes prose: the exchange stops in both directions.</summary>
    [Fact]
    public void DocumentMovedToDraft_IsNeverExchanged()
    {
        var id = Imported();
        var xml = XDocument.Load(files.ScrivxPath);
        var moved = xml.Descendants("BinderItem").Single(i => (string?)i.Attribute("UUID") == id);
        moved.Remove();
        xml.Descendants("BinderItem").Single(i => (string?)i.Attribute("UUID") == TestProject.Scene2).AddAfterSelf(moved);
        xml.Save(files.ScrivxPath);
        EditDocument(id, "Drugi wiersz", "Prose");
        var before = State();

        Assert.Equal(LinkState.Broken, State(id));
        Refused("in the manuscript", () => Sync.Push(project, store, id, confirm: true, force: true));
        Refused("in the manuscript", () => Sync.Pull(project, store, id, force: true));
        foreach (var operation in new[] { WriteOperation.PushToWiki, WriteOperation.SaveWikiConflict, WriteOperation.PullFromWiki })
        {
            Refused("outside the manuscript", () => writer.Apply(
                project, new ChangeRequest("test", operation, id, "", "", null, null), p => p.Write(WikiPaths.Prefix + Ala, [65])));
        }

        Refused("in the manuscript", () => writer.Apply(
            project, new ChangeRequest("test", WriteOperation.PullFromWiki, id, "", "", null, null),
            p => p.Write($"Files/Data/{id}/content.rtf", Encoding.ASCII.GetBytes("{\\rtf1 x}"))));
        Assert.Equal(before, State());
    }

    /// <summary>A document by the author exported to the wiki lies outside the wiki folder, so a pull does not change it.</summary>
    [Fact]
    public void Pull_RefusesDocumentsOutsideWikiFolder()
    {
        var id = project.Find("Nowy dokument ą").Id;
        exchange.Export(project, store, id, "Page");
        Assert.Equal(LinkState.Synced, State(id));
        File.AppendAllText(Article("Page.md"), "\nAn addition in the wiki.\n");
        var before = State();

        Assert.Equal(LinkState.Pull, State(id));
        Refused("is not among the pages", () => Sync.Pull(project, store, id, force: false));
        Assert.Equal(before, State());
    }

    [Fact]
    public void WithoutJournal_UnchangedArticleIsStillTheReference()
    {
        var id = Imported();
        Directory.Delete(Options.BackupDirectory!, recursive: true);
        Assert.Equal(LinkState.Synced, State(id));

        EditDocument(id, "Drugi wiersz", "Another line");
        Assert.Equal(LinkState.Push, State(id));

        EditArticle("Drugi wiersz", "Line from the wiki");
        Assert.Equal(LinkState.Broken, State(id));
    }

    [Theory]
    [InlineData(TestProject.Scene1, "Footnote: ", "Przypis: ", "zmierzchem")]
    [InlineData(TestProject.Scene2, "[Annotation: ", "[Adnotacja: ", "strona")]
    [InlineData(TestProject.Scene3, "Comment: ", "Komentarz: ", "Akapit")]
    public void PolishMarkersOfEarlierVersions_AreNotAChange(string source, string marker, string polish, string word)
    {
        var id = project.Find("Nowy dokument ą").Id;
        foreach (var file in Directory.EnumerateFiles(files.DataFile(source, ""), "content.*"))
        {
            File.Copy(file, files.DataFile(id, Path.GetFileName(file)), overwrite: true);
        }

        var path = exchange.Export(project, store, id, "Exported").WikiPath;
        var hash = store.Read(path).SyncHash;
        var journal = Assert.Single(Directory.EnumerateFiles(Options.BackupDirectory!, "changelog.jsonl", SearchOption.AllDirectories));
        foreach (var file in new[] { Article(path), journal })
        {
            var text = File.ReadAllText(file);
            Assert.Contains(marker, text, StringComparison.Ordinal);
            File.WriteAllText(file, text.Replace(marker, polish, StringComparison.Ordinal));
        }

        foreach (var file in new[] { Article(path), journal })
        {
            File.WriteAllText(file, File.ReadAllText(file).Replace(hash, store.Read(path).SyncHash, StringComparison.Ordinal));
        }

        Assert.Equal(LinkState.Synced, State(id));

        var before = store.Read(path).Unlinked;
        EditDocument(id, word, "changed");
        Assert.Equal(LinkState.Push, State(id));
        Sync.Push(project, store, id, confirm: true, force: false);

        // Paragraphs that the author has not changed keep the old marker.
        var after = store.Read(path).Unlinked;
        Assert.Contains("changed", after, StringComparison.Ordinal);
        Assert.Equal(before, after.Replace("changed", word, StringComparison.Ordinal));
        Assert.Equal(LinkState.Synced, State(id));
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
                throw new IOException("no space left");
            }

            inner.Write(path, content);
        }

        public void Delete(string path) => inner.Delete(path);
    }
}
