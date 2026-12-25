using System.Text;

using Scrivener.Core.Common.Exceptions;
using Scrivener.Core.Configuration.Models;
using Scrivener.Core.IO.Services;
using Scrivener.Core.Project.Models;
using Scrivener.Core.Project.Services;
using Scrivener.Core.Rtf.Models;
using Scrivener.Core.Rtf.Services;
using Scrivener.Core.Text.Services;
using Scrivener.Core.Writing.Services;
using Scrivener.Tests.Infrastructure;
using Scrivener.Wiki.Dialects.Services;
using Scrivener.Wiki.Exchange.Models;
using Scrivener.Wiki.Exchange.Services;
using Scrivener.Wiki.Storage.Services;
using Scrivener.Wiki.Synchronization.Models;
using Scrivener.Wiki.Synchronization.Services;

namespace Scrivener.Tests.Wiki;

/// <summary>Articles in their readable form and their return to wiki syntax.</summary>
public sealed class ArticleViewTests : IDisposable
{
    private const string Ala = "Postacie/Ala.md";
    private const string Text = """
        ---
        title: Ala
        ---
        Sails with [[Borys]] to [[Gród Żmijowy#Gate|the gród]], see [[Miejsca/Gród Żmijowy]] and [[Nobody]].
        Plain **[Borys](Borys.md#age)** and ![[Borys]].

        #### Matters *to* **the plot ł**

        > [!warning]- Beware of [[Borys|old Borys]]
        > Content ść

        > [!note]
        > No title ł

        - [ ] ask [[Borys]]
        - [x] done

        ```dataview
        LIST FROM [[Borys]]

          WHERE *x*
        ```

        | [[Borys]] | b |

        `[[Borys]]` <!-- [[Borys]] -->
        """;

    private readonly TestProject _files = new();
    private readonly string _root;
    private readonly ScrivenerProject _project;
    private readonly FileWikiStore _store;
    private readonly ProjectWriter _writer;
    private readonly WikiExchange _exchange;
    private readonly WikiSync _sync;

    public ArticleViewTests()
    {
        _root = Path.Combine(_files.Root, "Wiki");
        Write(Ala, Text);
        Write("Postacie/Borys.md", "Knows [[Ala]].\n");
        Write("Miejsca/Gród Żmijowy.md", "A city.\n");
        _project = _files.Open();
        foreach (var item in _project.ItemsWithTrash().Where(i => i.Parent is not null))
        {
            Directory.CreateDirectory(_files.DataFile(item.Id, ""));
        }

        var options = new ServerOptions { ProjectRoots = [_files.Root], AllowWrites = true, BackupDirectory = Path.Combine(_files.Root, "backups"), WikiRoot = _root };
        _writer = new ProjectWriter(options, new WritePolicy(options, new ProjectAccess(options, new FakeProcessDetector(false))), new AtomicFileWriter(), TimeProvider.System);
        var editor = new ProjectEditor(_writer, options, TimeProvider.System);
        _exchange = new WikiExchange(editor, TimeProvider.System);
        _sync = new WikiSync(editor, TimeProvider.System);
        _store = new FileWikiStore(_root, new WikilinksDialect());
    }

    public void Dispose() => _files.Dispose();

    private void Write(string path, string text)
    {
        var full = Path.Combine([_root, .. path.Split('/')]);
        Directory.CreateDirectory(Path.GetDirectoryName(full)!);
        File.WriteAllText(full, text.ReplaceLineEndings("\n"));
    }

    private string Import(string path) => _exchange.Import(_project, _store, path, null).Id;

    private (string Ala, string Borys, string Place) ImportAll()
    {
        var (borys, place) = (Import("Postacie/Borys.md"), Import("Miejsca/Gród Żmijowy.md"));
        return (Import(Ala), borys, place);
    }

    private RtfDocument Read(string id) => _project.ReadContent(_project.Find(id));

    private LinkStatus Status(string id) => Assert.Single(_sync.Status(_project, _store, id, null));

    /// <summary>An edit by the author: the same document with different Markdown.</summary>
    private void Edit(string id, Func<string, string> change)
    {
        var (rtf, styles) = RtfWriter.FromMarkdown(change(Read(id).ToMarkdown()), null, _project.Styles);
        File.WriteAllBytes(_files.DataFile(id, "content.rtf"), rtf);
        File.WriteAllBytes(_files.DataFile(id, "content.styles"), styles ?? []);
    }

    private string Pushed(string id)
    {
        Assert.Equal(LinkState.Push, Status(id).State);
        _sync.Push(_project, _store, id, PushStep.Write, OtherSideChanges.Protect);
        Assert.Equal((LinkState.Synced, false), (Status(id).State, Status(id).IsOutdated));
        return _store.Read(Ala).Unlinked;
    }

    [Fact]
    public void Import_ShowsReadableText()
    {
        var (ala, borys, place) = ImportAll();
        var text = Read(ala).PlainText;

        Assert.Contains("Sails with Borys to the gród, see Gród Żmijowy and [[Nobody]].\nPlain Borys and ![[Borys]].", text, StringComparison.Ordinal);
        Assert.Contains("\nMatters *to* the plot ł\nBeware of old Borys\nContent ść\nNote\nNo title ł\n☐ ask Borys\n☑ done\n".Replace("*", "", StringComparison.Ordinal), text, StringComparison.Ordinal);
        Assert.Contains("\nLIST FROM [[Borys]]\n\n  WHERE *x*\n| [[Borys]] | b |\n[[Borys]] <!-- [[Borys]] -->", text, StringComparison.Ordinal);
        Assert.DoesNotContain("```", text, StringComparison.Ordinal);
        var links = Read(ala).Paragraphs.SelectMany(p => p.Runs).Where(r => r.Style.Link is not null).Select(r => (r.Text, r.Style.Link)).ToList();
        Assert.Contains(("the gród", "scrivlnk://" + place), links);
        Assert.Contains(("old Borys", "scrivlnk://" + borys), links);
        Assert.Equal(4, Read(ala).Paragraphs.Count(p => p.IsQuote));
        Assert.Equal((LinkState.Synced, false), (Status(ala).State, Status(ala).IsOutdated));
        Assert.Empty(IntegrityCheck.Run(_project));
    }

    /// <summary>The file header is enough: the server reads the dimensions and copies the rest without decoding.</summary>
    private static byte[] Png(int width, int height) =>
        [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0, 0, 0, 13, .. "IHDR"u8, 0, 0, (byte)(width >> 8), (byte)width, 0, 0, (byte)(height >> 8), (byte)height, 8, 2, 0, 0, 0];

    private static byte[] Jpeg(int width, int height) =>
        [0xFF, 0xD8, 0xFF, 0xE0, 0, 4, 1, 2, 0xFF, 0xC0, 0, 11, 8, (byte)(height >> 8), (byte)height, (byte)(width >> 8), (byte)width, 1, 1, 0x11, 0, 0xFF, 0xD9];

    private void WriteImage(string path, byte[] content)
    {
        Write(path, "");
        File.WriteAllBytes(Path.Combine([_root, .. path.Split('/')]), content);
    }

    private string Rtf(string id) => File.ReadAllText(_files.DataFile(id, "content.rtf"), Encoding.Latin1);

    private const string WithImages = "Beginning ą.\n\n![[map żmij.png|300]]\n\nNext to ![Ala](../Pictures/ala.jpg \"Portrait\") he stands.\n\n![[missing.png]] and ![x](https://example.com/x.png)\n";

    private string ImportWithImages(string text = WithImages)
    {
        WriteImage("Pictures/map żmij.png", Png(1200, 600));
        WriteImage("Pictures/ala.jpg", Jpeg(100, 200));
        Write(Ala, text);
        return Import(Ala);
    }

    [Fact]
    public void Import_EmbedsImages()
    {
        var id = ImportWithImages();

        Assert.Contains("{\\*\\shppict{\\pict\\picw1200\\pich600\\picwgoal4500\\pichgoal2250\\pngblip 89504e47", Rtf(id), StringComparison.Ordinal);
        Assert.Contains("{\\*\\shppict{\\pict\\picw100\\pich200\\picwgoal1500\\pichgoal3000\\jpegblip ffd8", Rtf(id), StringComparison.Ordinal);
        Assert.Equal(2, Read(id).ImageCount);
        Assert.Contains("\n\n![image]\n\nNext to ![image] he stands.\n\n!", Read(id).ToMarkdown(), StringComparison.Ordinal);
        Assert.Contains("![[missing.png]] and ![x](https://example.com/x.png)", Read(id).PlainText, StringComparison.Ordinal);
        Assert.DoesNotContain("image", Read(id).PlainText, StringComparison.Ordinal);
        Assert.Equal((LinkState.Synced, false), (Status(id).State, Status(id).IsOutdated));
        Assert.Empty(IntegrityCheck.Run(_project));
    }

    [Theory]
    [InlineData("Next to ![image] he stands.", "Right next to ![image] he sits.", "Right next to ![Ala](../Pictures/ala.jpg \"Portrait\") he sits.")]
    [InlineData("Beginning ą.\n\n![image]", "![image]\n\nBeginning ą.", "![[map żmij.png|300]]\n\nBeginning ą.")]
    [InlineData("Next to ![image] he stands.", "He stands.", "He stands.")]
    public void Push_KeepsImageSource(string shown, string changed, string expected)
    {
        var id = ImportWithImages();
        EditWithImages(id, shown, changed);

        Assert.Contains(expected, Pushed(id), StringComparison.Ordinal);
        Assert.DoesNotContain(RtfDocument.ImageText, _store.Read(Ala).Unlinked, StringComparison.Ordinal);
    }

    [Fact]
    public void ImageInsertedInScrivener_IsNeverRemovedByPull()
    {
        var id = ImportWithImages("Text.\n");
        EditWithImages(id, "Text.", "Text.\n\n![image]");
        var before = Rtf(id);

        Assert.Throws<ScrivenerException>(() => _sync.Pull(_project, _store, id, OtherSideChanges.Discard));
        Assert.Contains("Text.\n\n![image]", Pushed(id), StringComparison.Ordinal);
        Assert.Throws<ScrivenerException>(() => _sync.Pull(_project, _store, id, OtherSideChanges.Discard));
        Assert.Equal(before, Rtf(id));
    }

    [Fact]
    public void MissingImage_AppearsAfterPull_AndRemovedFileDoesNotChangeStatus()
    {
        var id = ImportWithImages();
        WriteImage("missing.png", Png(10, 10));

        Assert.Equal((LinkState.Synced, true), (Status(id).State, Status(id).IsOutdated));
        _sync.Pull(_project, _store, id, OtherSideChanges.Protect);
        Assert.Equal(3, Read(id).ImageCount);

        File.Delete(Path.Combine(_root, "missing.png"));
        Assert.Equal((LinkState.Synced, false), (Status(id).State, Status(id).IsOutdated));
    }

    [Fact]
    public void ForcedPull_ReadsReplacedImageAgain()
    {
        var id = ImportWithImages();
        WriteImage("Pictures/ala.jpg", Jpeg(300, 200));
        Assert.Contains("no change", _sync.Pull(_project, _store, id, OtherSideChanges.Protect).Outcome, StringComparison.Ordinal);

        _sync.Pull(_project, _store, id, OtherSideChanges.Discard);

        Assert.Contains("\\picw300\\pich200", Rtf(id), StringComparison.Ordinal);
        Assert.Equal(LinkState.Synced, Status(id).State);
    }

    [Theory]
    [InlineData("![[../secret.png]]")]
    [InlineData("![x](../../secret.png)")]
    [InlineData("![[damaged.png]]")]
    [InlineData("![[.hidden/a.png]]")]
    [InlineData("![[drawing.svg]]")]
    [InlineData("`![[good.png]]`")]
    public void UnusableImage_StaysLiteral(string embed)
    {
        File.WriteAllBytes(Path.Combine(_files.Root, "secret.png"), Png(1, 1));
        WriteImage("damaged.png", [1, 2, 3]);
        WriteImage(".hidden/a.png", Png(1, 1));
        WriteImage("drawing.svg", Png(1, 1));
        WriteImage("good.png", Png(1, 1));
        var id = ImportWithImages($"Text {embed}.\n");

        Assert.Equal(0, Read(id).ImageCount);
        Assert.Contains(embed.Trim('`'), Read(id).PlainText, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(1024, 1024, 0, 8640, 8640)]
    [InlineData(100, 50, 0, 1500, 750)]
    [InlineData(100, 50, 200, 3000, 1500)]
    [InlineData(500, 5000, 0, 1200, 12000)]
    public void ImageSize_FitsThePage(int width, int height, int wanted, int expectedWidth, int expectedHeight) =>
        Assert.Equal((expectedWidth, expectedHeight), (RtfImage.Read(Png(width, height))! with { DisplayWidth = wanted }).Size);

    /// <summary>An edit by the author in a document with images; inserts images in place of ![image].</summary>
    private void EditWithImages(string id, string shown, string changed)
    {
        var text = Read(id).ToMarkdown();
        Assert.Contains(shown, text, StringComparison.Ordinal);
        text = text.Replace(shown, changed, StringComparison.Ordinal).Replace(RtfDocument.ImageText, "![](scrivimg://x)", StringComparison.Ordinal);
        var (rtf, styles) = RtfWriter.FromMarkdown(text, null, _project.Styles, _ => RtfImage.Read(Png(1, 1)));
        File.WriteAllBytes(_files.DataFile(id, "content.rtf"), rtf);
        File.WriteAllBytes(_files.DataFile(id, "content.styles"), styles ?? []);
    }

    [Theory]
    [InlineData("Sails", "Żegluje", "Sails", "Żegluje")]
    [InlineData("[the gród]", "[the city]", "|the gród", "|the city")]
    [InlineData("**Beware of**", "**Watch out for**", "Beware of", "Watch out for")]
    [InlineData("**Matters", "**Really matters", "#### Matters *to* **the plot ł**", "#### Really matters ***to*** the plot ł")]
    [InlineData("☐ ask", "☑ question", "[ ] ask", "[x] question")]
    [InlineData("LIST FROM", "TABLE FROM", "LIST FROM", "TABLE FROM")]
    [InlineData("No title ł", "With a title ł", "No title ł", "With a title ł")]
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
        Assert.Equal(wanted.Replace("***to***", "*to*", StringComparison.Ordinal), result.Replace("***to***", "*to*", StringComparison.Ordinal));
    }

    /// <summary>In a table, unchanged rows and the alignment stay, and the link text has a backslash before the pipe.</summary>
    [Fact]
    public void Push_ChangesOnlyEditedTableRow()
    {
        const string table = "|Who|Where|\n|:--|--:|\n|[[Borys\\|he]]|[[Gród Żmijowy#Gate\\|gród]]|\n|[[Nobody]]|nowhere|\n";
        Write(Ala, table);
        var (id, borys, _) = ImportAll();
        Assert.Contains("\nhe\tgród\n", Read(id).PlainText + "\n", StringComparison.Ordinal);
        Edit(id, text => text.Replace("nowhere", $"[at his place](scrivlnk://{borys})", StringComparison.Ordinal));
        Assert.Equal(table.Replace("|[[Nobody]]|nowhere|", "| [[Nobody]] | [[Borys\\|at his place]] |", StringComparison.Ordinal), Pushed(id));

        Edit(id, text => text.Replace("[gród]", "[city]", StringComparison.Ordinal));
        Assert.Contains("| [[Borys\\|he]] | [[Gród Żmijowy#Gate\\|city]] |\n", Pushed(id), StringComparison.Ordinal);
    }

    [Fact]
    public void Push_WritesNewLinksInWikiSyntax()
    {
        var (ala, borys, place) = ImportAll();
        Edit(ala, text => text + $"\n\nNew [Borys](scrivlnk://{borys}), [friend](scrivlnk://{borys}), [city](scrivlnk://{place}) and [scene](scrivlnk://{TestProject.Scene1}).");

        Assert.EndsWith(
            $"\n\nNew [[Borys]], [[Borys|friend]], [[Gród Żmijowy|city]] and [scene](scrivlnk://{TestProject.Scene1}).", Pushed(ala).TrimEnd(), StringComparison.Ordinal);
    }

    /// <summary>An article imported later becomes clickable after a refresh and does not look like a change by the author.</summary>
    [Fact]
    public void LaterImport_MakesDocumentOutdated_AndPullRefreshesIt()
    {
        var id = Import(Ala);
        Assert.Contains("with [[Borys]] to", Read(id).PlainText, StringComparison.Ordinal);
        Assert.False(Status(id).IsOutdated);
        var article = _store.Read(Ala).Unlinked;

        Import("Postacie/Borys.md");
        Assert.Equal((LinkState.Synced, true), (Status(id).State, Status(id).IsOutdated));
        // Without a refresh, a change of another paragraph does not rewrite the links.
        Edit(id, text => text.Replace("No title ł", "Another", StringComparison.Ordinal));
        Assert.Equal(LinkState.Push, Status(id).State);
        _sync.Push(_project, _store, id, PushStep.Write, OtherSideChanges.Protect);
        Assert.Equal(article.Replace("No title ł", "Another", StringComparison.Ordinal), _store.Read(Ala).Unlinked);

        Assert.Contains("refreshed", _sync.Pull(_project, _store, id, OtherSideChanges.Protect).Outcome, StringComparison.Ordinal);
        Assert.Contains("with Borys to", Read(id).PlainText, StringComparison.Ordinal);
        Assert.Equal((LinkState.Synced, false), (Status(id).State, Status(id).IsOutdated));
        _writer.UndoLast(_project);
        Assert.True(Status(id).IsOutdated);
    }

    /// <summary>A document from a server version that showed all syntax literally.</summary>
    [Fact]
    public void LiteralDocument_IsSyncedButOutdated()
    {
        var id = ImportAll().Ala;
        var (rtf, _) = RtfWriter.FromMarkdown(_store.Read(Ala).Body, null, StyleSheet.Empty);
        File.WriteAllBytes(_files.DataFile(id, "content.rtf"), rtf);
        File.Delete(_files.DataFile(id, "content.styles"));
        Assert.Contains("> [!warning]- Beware of [[Borys|old Borys]]", Read(id).PlainText, StringComparison.Ordinal);

        Assert.Equal((LinkState.Synced, true), (Status(id).State, Status(id).IsOutdated));
        _sync.Pull(_project, _store, id, OtherSideChanges.Protect);
        Assert.False(Status(id).IsOutdated);
    }

    [Fact]
    public void Export_WritesWikiLinks()
    {
        var (ala, borys, _) = ImportAll();
        var note = _project.Find("Miejsce: Gród Żmijowy");
        Edit(note.Id, _ => $"See [Borys](scrivlnk://{borys}) and [her ą](scrivlnk://{ala}).");

        _exchange.Export(_project, _store, note.Id, "Notes/Gród");

        Assert.EndsWith("\n\nSee [[Borys]] and [[Ala|her ą]].\n", _store.Read("Notes/Gród.md").Unlinked, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("Postacie/Borys.md", "[x](Borys.md)")]
    [InlineData("Miejsca/Gród (old) #1.md", "[x](<../Miejsca/Gród (old) %231.md>)")]
    [InlineData("File.md", "[x](../File.md)")]
    public void MarkdownDialect_WritesRelativeLinks(string target, string expected)
    {
        var dialect = new MarkdownDialect();

        Assert.Equal(expected, dialect.Write(target, "x", Ala, []));
        Assert.Equal(target, dialect.Resolve(Assert.Single(dialect.FindLinks(expected)), Ala, [target]));
    }

    /// <summary>Random layouts: without changes the file stays identical, and after an edit importing again gives what the document has.</summary>
    [Fact]
    public void RandomArticles_SurviveBothDirections()
    {
        ImportAll();
        WriteImage("map.png", Png(10, 10));
        string[] lines =
        [
            "", "", "plain ł", "with [[Borys]] and [[Borys|him]]", "**[[Borys]]** *[[Gród Żmijowy|gród]]*", "[Borys](Borys.md) [[Nobody]]", "# Heading ł [[Borys]]",
            "### Third", "##### *Fifth ą* [[Borys]]", "> [!note]", "> [!tip]+ Title ł [[Borys]]", "> quote", "- [ ] task", "* [X] [[Borys]]", "- item",
            "    - [ ] deeper ę", "1. [x] number", "```sql", "```", "~~~", "| [[Borys]] | x |", "|a|[[Borys\\|him]]|", "|:--|--:|", "| --- | --- |", "| --- |", "| too | many | cells ó |", "| 1 |", "with `code` and `` `x` ``", "<b>[[Borys]]</b>", "`[[Borys]]`", "%% [[Borys]] %%", "---", "☐ sign", "  indented ę [[Borys]]",
            "<!--", "-->", "![[map.png]]", "with ![[map.png|20]] and ![m](../map.png)", "**![[map.png]]**", "- ![[map.png]]", "| ![[map.png\\|20]] | [[Borys]] |",
        ];
        var linked = new LinkedArticles(_project, _store);
        var comments = new Dictionary<string, DocumentComment>();
        var random = new Random(3);
        for (var round = 0; round < 1500; round++)
        {
            string Any() => string.Join('\n', Enumerable.Range(0, random.Next(1, 12)).Select(_ => lines[random.Next(lines.Length)]));
            var (source, other) = (Any(), Any());
            var view = linked.View(Ala, source);
            var document = MarkdownMerge.Render(view.Show(source), _project.Styles);
            if (document.ToMarkdown().Length > 0)
            {
                Assert.Equal(source, MarkdownMerge.Apply(source, document, comments, _project.Styles, view));
            }

            Assert.Equal(view.Show(source), view.Show(view.Show(source)));
            var edited = MarkdownMerge.Render(view.Show(other), _project.Styles);
            var merged = MarkdownMerge.Apply(source, edited, comments, _project.Styles, view);
            Assert.Equal(Words(edited), Words(MarkdownMerge.Render(view.Show(merged), _project.Styles)));
        }

        // Fences and numbers depend on the neighbors; text and links must not be lost. An image from outside the article comes back as ![image].
        // Empty code blocks differ only in the fence, so the form from the article stays.
        static string Words(RtfDocument document) => string.Join('\n', document.Paragraphs
            .Select(p => p.Text.Replace(RtfDocument.ImageCharacter.ToString(), RtfDocument.ImageText, StringComparison.Ordinal).Trim())
            .Select(t => t is "~~~" or "```sql" ? "```" : t).Where(t => t.Length > 0));
    }
}