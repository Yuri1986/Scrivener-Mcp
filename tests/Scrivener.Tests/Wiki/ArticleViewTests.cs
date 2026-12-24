using System.Text;
using Scrivener.Core.Configuration;
using Scrivener.Core.IO;
using Scrivener.Core.Project;
using Scrivener.Core.Rtf;
using Scrivener.Core.Text;
using Scrivener.Core.Writing;
using Scrivener.Tests.Infrastructure;
using Scrivener.Wiki;

namespace Scrivener.Tests.Wiki;

/// <summary>Artykuły w postaci do czytania i ich powrót do składni wiki.</summary>
public sealed class ArticleViewTests : IDisposable
{
    private const string Ala = "Postacie/Ala.md";
    private const string Text = """
        ---
        title: Ala
        ---
        Pływa z [[Borys]] do [[Gród Żmijowy#Brama|grodu]], zob. [[Miejsca/Gród Żmijowy]] i [[Nikt]].
        Zwykły **[Borys](Borys.md#wiek)** i ![[Borys]].

        #### Ważne *dla* **fabuły**

        > [!warning]- Uwaga na [[Borys|Borysa]]
        > Treść

        > [!note]
        > Bez tytułu

        - [ ] zapytać [[Borys]]
        - [x] zrobione

        ```dataview
        LIST FROM [[Borys]]

          WHERE *x*
        ```

        | [[Borys]] | b |

        `[[Borys]]` <!-- [[Borys]] -->
        """;

    private readonly TestProject files = new();
    private readonly string root;
    private readonly ScrivenerProject project;
    private readonly FileWikiStore store;
    private readonly ProjectWriter writer;
    private readonly WikiExchange exchange;
    private readonly WikiSync sync;

    public ArticleViewTests()
    {
        root = Path.Combine(files.Root, "Wiki");
        Write(Ala, Text);
        Write("Postacie/Borys.md", "Zna [[Ala]].\n");
        Write("Miejsca/Gród Żmijowy.md", "Miasto.\n");
        project = files.Open();
        foreach (var item in project.Items(includeTrash: true).Where(i => i.Parent is not null))
        {
            Directory.CreateDirectory(files.DataFile(item.Id, ""));
        }

        var options = new ServerOptions { ProjectRoots = [files.Root], AllowWrites = true, BackupDirectory = Path.Combine(files.Root, "kopie"), WikiRoot = root };
        writer = new ProjectWriter(options, new WritePolicy(options, new ProjectAccess(options, new FakeProcessDetector(false))), new AtomicFileWriter());
        var editor = new ProjectEditor(writer, options, TimeProvider.System);
        exchange = new WikiExchange(editor, TimeProvider.System);
        sync = new WikiSync(editor, TimeProvider.System);
        store = new FileWikiStore(root, new WikilinksDialect());
    }

    public void Dispose() => files.Dispose();

    private void Write(string path, string text)
    {
        var full = Path.Combine([root, .. path.Split('/')]);
        Directory.CreateDirectory(Path.GetDirectoryName(full)!);
        File.WriteAllText(full, text.ReplaceLineEndings("\n"));
    }

    private string Import(string path) => exchange.Import(project, store, path, null).Id;

    private (string Ala, string Borys, string Gród) ImportAll()
    {
        var (borys, place) = (Import("Postacie/Borys.md"), Import("Miejsca/Gród Żmijowy.md"));
        return (Import(Ala), borys, place);
    }

    private RtfDocument Read(string id) => project.ReadContent(project.Find(id));

    private LinkStatus Status(string id) => Assert.Single(sync.Status(project, store, id, null));

    /// <summary>Edycja autora: ten sam dokument z innym Markdown.</summary>
    private void Edit(string id, Func<string, string> change)
    {
        var (rtf, styles) = RtfWriter.FromMarkdown(change(Read(id).ToMarkdown()), null, project.Styles);
        File.WriteAllBytes(files.DataFile(id, "content.rtf"), rtf);
        File.WriteAllBytes(files.DataFile(id, "content.styles"), styles ?? []);
    }

    private string Pushed(string id)
    {
        Assert.Equal(LinkState.Push, Status(id).State);
        sync.Push(project, store, id, confirm: true, force: false);
        Assert.Equal((LinkState.Synced, false), (Status(id).State, Status(id).IsOutdated));
        return store.Read(Ala).Unlinked;
    }

    [Fact]
    public void Import_ShowsReadableText()
    {
        var (ala, borys, place) = ImportAll();
        var text = Read(ala).PlainText;

        Assert.Contains("Pływa z Borys do grodu, zob. Gród Żmijowy i [[Nikt]].\nZwykły Borys i ![[Borys]].", text, StringComparison.Ordinal);
        Assert.Contains("\nWażne *dla* fabuły\nUwaga na Borysa\nTreść\nNote\nBez tytułu\n☐ zapytać Borys\n☑ zrobione\n".Replace("*", "", StringComparison.Ordinal), text, StringComparison.Ordinal);
        Assert.Contains("\nLIST FROM [[Borys]]\n\n  WHERE *x*\n| [[Borys]] | b |\n[[Borys]] <!-- [[Borys]] -->", text, StringComparison.Ordinal);
        Assert.DoesNotContain("```", text, StringComparison.Ordinal);
        var links = Read(ala).Paragraphs.SelectMany(p => p.Runs).Where(r => r.Style.Link is not null).Select(r => (r.Text, r.Style.Link)).ToList();
        Assert.Contains(("grodu", "scrivlnk://" + place), links);
        Assert.Contains(("Borysa", "scrivlnk://" + borys), links);
        Assert.Equal(4, Read(ala).Paragraphs.Count(p => p.IsQuote));
        Assert.Equal((LinkState.Synced, false), (Status(ala).State, Status(ala).IsOutdated));
        Assert.Empty(IntegrityCheck.Run(project));
    }

    [Theory]
    [InlineData("Pływa", "Żegluje", "Pływa", "Żegluje")]
    [InlineData("[grodu]", "[miasta]", "|grodu", "|miasta")]
    [InlineData("**Uwaga na**", "**Baczność przed**", "Uwaga na", "Baczność przed")]
    [InlineData("**Ważne", "**Bardzo ważne", "#### Ważne *dla* **fabuły**", "#### Bardzo ważne ***dla*** fabuły")]
    [InlineData("☐ zapytać", "☑ spytać", "[ ] zapytać", "[x] spytać")]
    [InlineData("LIST FROM", "TABLE FROM", "LIST FROM", "TABLE FROM")]
    [InlineData("Bez tytułu", "Z tytułem", "Bez tytułu", "Z tytułem")]
    public void Push_RestoresWikiSyntaxOfEditedParagraph(string shown, string changed, string source, string expected)
    {
        var id = ImportAll().Ala;
        Edit(id, text =>
        {
            Assert.Contains(shown, text, StringComparison.Ordinal);
            return text.Replace(shown, changed, StringComparison.Ordinal);
        });

        var result = Pushed(id);

        var wanted = Text.ReplaceLineEndings("\n").Replace(source, expected, StringComparison.Ordinal);
        Assert.Equal(wanted.Replace("***dla***", "*dla*", StringComparison.Ordinal), result.Replace("***dla***", "*dla*", StringComparison.Ordinal));
    }

    /// <summary>W tabeli niezmienione wiersze i wyrównanie zostają, a tekst linku ma ukośnik przed kreską.</summary>
    [Fact]
    public void Push_ChangesOnlyEditedTableRow()
    {
        const string Table = "|Kto|Gdzie|\n|:--|--:|\n|[[Borys\\|on]]|[[Gród Żmijowy#Brama\\|gród]]|\n|[[Nikt]]|nigdzie|\n";
        Write(Ala, Table);
        var (id, borys, _) = ImportAll();
        Assert.Contains("\non\tgród\n", Read(id).PlainText + "\n", StringComparison.Ordinal);
        Edit(id, text => text.Replace("nigdzie", $"[u niego](scrivlnk://{borys})", StringComparison.Ordinal));
        Assert.Equal(Table.Replace("|[[Nikt]]|nigdzie|", "| [[Nikt]] | [[Borys\\|u niego]] |", StringComparison.Ordinal), Pushed(id));

        Edit(id, text => text.Replace("[gród]", "[miasto]", StringComparison.Ordinal));
        Assert.Contains("| [[Borys\\|on]] | [[Gród Żmijowy#Brama\\|miasto]] |\n", Pushed(id), StringComparison.Ordinal);
    }

    [Fact]
    public void Push_WritesNewLinksInWikiSyntax()
    {
        var (ala, borys, place) = ImportAll();
        Edit(ala, text => text + $"\n\nNowy [Borys](scrivlnk://{borys}), [kolega](scrivlnk://{borys}), [miasto](scrivlnk://{place}) i [scena](scrivlnk://{TestProject.Scene1}).");

        Assert.EndsWith(
            $"\n\nNowy [[Borys]], [[Borys|kolega]], [[Gród Żmijowy|miasto]] i [scena](scrivlnk://{TestProject.Scene1}).", Pushed(ala).TrimEnd(), StringComparison.Ordinal);
    }

    /// <summary>Artykuł zaimportowany później staje się klikalny po odświeżeniu, a nie wygląda na zmianę autora.</summary>
    [Fact]
    public void LaterImport_MakesDocumentOutdated_AndPullRefreshesIt()
    {
        var id = Import(Ala);
        Assert.Contains("z [[Borys]] do", Read(id).PlainText, StringComparison.Ordinal);
        Assert.False(Status(id).IsOutdated);
        var article = store.Read(Ala).Unlinked;

        Import("Postacie/Borys.md");
        Assert.Equal((LinkState.Synced, true), (Status(id).State, Status(id).IsOutdated));
        // Bez odświeżenia zmiana innego akapitu nie przepisuje linków.
        Edit(id, text => text.Replace("Bez tytułu", "Inny", StringComparison.Ordinal));
        Assert.Equal(LinkState.Push, Status(id).State);
        sync.Push(project, store, id, confirm: true, force: false);
        Assert.Equal(article.Replace("Bez tytułu", "Inny", StringComparison.Ordinal), store.Read(Ala).Unlinked);

        Assert.Contains("odświeżono", sync.Pull(project, store, id, force: false).Outcome, StringComparison.Ordinal);
        Assert.Contains("z Borys do", Read(id).PlainText, StringComparison.Ordinal);
        Assert.Equal((LinkState.Synced, false), (Status(id).State, Status(id).IsOutdated));
        writer.UndoLast(project);
        Assert.True(Status(id).IsOutdated);
    }

    /// <summary>Dokument z wersji serwera, która pokazywała całą składnię dosłownie.</summary>
    [Fact]
    public void LiteralDocument_IsSyncedButOutdated()
    {
        var id = ImportAll().Ala;
        var (rtf, _) = RtfWriter.FromMarkdown(store.Read(Ala).Body, null, StyleSheet.Empty);
        File.WriteAllBytes(files.DataFile(id, "content.rtf"), rtf);
        File.Delete(files.DataFile(id, "content.styles"));
        Assert.Contains("> [!warning]- Uwaga na [[Borys|Borysa]]", Read(id).PlainText, StringComparison.Ordinal);

        Assert.Equal((LinkState.Synced, true), (Status(id).State, Status(id).IsOutdated));
        sync.Pull(project, store, id, force: false);
        Assert.False(Status(id).IsOutdated);
    }

    [Fact]
    public void Export_WritesWikiLinks()
    {
        var (ala, borys, _) = ImportAll();
        var note = project.Find("Miejsce: Gród Żmijowy");
        Edit(note.Id, _ => $"Zob. [Borys](scrivlnk://{borys}) i [ją](scrivlnk://{ala}).");

        exchange.Export(project, store, note.Id, "Notatki/Gród");

        Assert.EndsWith("\n\nZob. [[Borys]] i [[Ala|ją]].\n", store.Read("Notatki/Gród.md").Unlinked, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("Postacie/Borys.md", "[x](Borys.md)")]
    [InlineData("Miejsca/Gród (stary) #1.md", "[x](<../Miejsca/Gród (stary) %231.md>)")]
    [InlineData("Plik.md", "[x](../Plik.md)")]
    public void MarkdownDialect_WritesRelativeLinks(string target, string expected)
    {
        var dialect = new MarkdownDialect();

        Assert.Equal(expected, dialect.Write(target, "x", Ala, []));
        Assert.Equal(target, dialect.Resolve(Assert.Single(dialect.FindLinks(expected)), Ala, [target]));
    }

    /// <summary>Losowe układy: bez zmian plik zostaje identyczny, a po edycji ponowny import daje to, co w dokumencie.</summary>
    [Fact]
    public void RandomArticles_SurviveBothDirections()
    {
        ImportAll();
        string[] lines =
        [
            "", "", "zwykły", "z [[Borys]] i [[Borys|nim]]", "**[[Borys]]** *[[Gród Żmijowy|gród]]*", "[Borys](Borys.md) [[Nikt]]", "# Nagłówek [[Borys]]",
            "### Trzeci", "##### *Piąty* [[Borys]]", "> [!note]", "> [!tip]+ Tytuł [[Borys]]", "> cytat", "- [ ] zadanie", "* [X] [[Borys]]", "- punkt",
            "    - [ ] głębiej", "1. [x] numer", "```sql", "```", "~~~", "| [[Borys]] | x |", "|a|[[Borys\\|nim]]|", "|:--|--:|", "| --- | --- |", "| --- |", "| za | dużo | komórek |", "| 1 |", "z `kodem` i `` `x` ``", "<b>[[Borys]]</b>", "`[[Borys]]`", "%% [[Borys]] %%", "---", "☐ znak", "  wcięty [[Borys]]",
            "<!--", "-->",
        ];
        var linked = new LinkedArticles(project, store);
        var comments = new Dictionary<string, DocumentComment>();
        var random = new Random(3);
        for (var round = 0; round < 1500; round++)
        {
            string Any() => string.Join('\n', Enumerable.Range(0, random.Next(1, 12)).Select(_ => lines[random.Next(lines.Length)]));
            var (source, other) = (Any(), Any());
            var view = linked.View(Ala, source);
            var document = MarkdownMerge.Render(view.Show(source), project.Styles);
            if (document.ToMarkdown().Length > 0)
            {
                Assert.Equal(source, MarkdownMerge.Apply(source, document, comments, project.Styles, view));
            }

            Assert.Equal(view.Show(source), view.Show(view.Show(source)));
            var edited = MarkdownMerge.Render(view.Show(other), project.Styles);
            var merged = MarkdownMerge.Apply(source, edited, comments, project.Styles, view);
            Assert.Equal(Words(edited), Words(MarkdownMerge.Render(view.Show(merged), project.Styles)));
        }

        // Ogrodzenia i numery zależą od sąsiadów; tekst i linki nie mogą zginąć.
        static string Words(RtfDocument document) => string.Join('\n', document.Paragraphs.Select(p => p.Text.Trim()).Where(t => t.Length > 0));
    }
}
