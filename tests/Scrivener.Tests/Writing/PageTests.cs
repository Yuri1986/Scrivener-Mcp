using System.Text;
using Scrivener.Core;
using Scrivener.Core.Configuration;
using Scrivener.Core.IO;
using Scrivener.Core.Project;
using Scrivener.Core.Writing;
using Scrivener.Tests.Infrastructure;

namespace Scrivener.Tests.Writing;

public sealed class PageTests : IDisposable
{
    private readonly TestProject files = new();
    private readonly ProjectWriter writer;
    private readonly ProjectEditor editor;
    private readonly ScrivenerProject project;

    public PageTests()
    {
        var options = new ServerOptions { ProjectRoots = [files.Root], AllowWrites = true, BackupDirectory = Path.Combine(files.Root, "backups") };
        writer = new ProjectWriter(options, new WritePolicy(options, new ProjectAccess(options, new FakeProcessDetector(false))), new AtomicFileWriter());
        editor = new ProjectEditor(writer, options, TimeProvider.System);
        project = files.Open();
    }

    public void Dispose() => files.Dispose();

    private string Read(string document) => project.ReadContent(project.Find(document)).ToMarkdown();

    private Dictionary<string, string> State() => Directory.EnumerateFileSystemEntries(files.DirectoryPath, "*", SearchOption.AllDirectories)
        .ToDictionary(f => f, f => File.Exists(f) ? Convert.ToBase64String(File.ReadAllBytes(f)) : "directory");

    [Fact]
    public void Page_IsCreatedInInboxBeforeTrash_AndUndoRestoresEveryByte()
    {
        var before = State();
        var result = editor.CreatePage(project, "Postać: Żaneta & \"spółka\"", "# Żaneta\n\n> Źdźbło", "Postacie");

        Assert.Equal(["Claude Folder", "Postacie"], result.CreatedFolders);
        var page = project.Find(result.Id);
        Assert.Equal("Claude Folder/Postacie/Postać: Żaneta & \"spółka\"", page.Path);
        Assert.Equal(["Szkic", "Badania", "Claude Folder", "Kosz"], project.Roots.Select(r => r.Title));
        Assert.Equal("# Żaneta\n\n> Źdźbło", Read(result.Id));

        // content.styles has no checksum, and the font comes from the project.
        var checksums = File.ReadAllText(files.DataFile("", "docs.checksum"));
        Assert.Contains($"{result.Id}/content.rtf=", checksums, StringComparison.Ordinal);
        Assert.DoesNotContain("content.styles", checksums, StringComparison.Ordinal);
        var header = File.ReadAllText(files.DataFile(TestProject.Scene1, "content.rtf")).Split("\\pard")[0];
        Assert.StartsWith(header, File.ReadAllText(files.DataFile(result.Id, "content.rtf")), StringComparison.Ordinal);

        writer.UndoLast(project);
        Assert.Equal(before, State());
    }

    [Fact]
    public void SecondPage_ReusesFolders()
    {
        editor.CreatePage(project, "a", "x", "Postacie");
        Assert.Empty(editor.CreatePage(project, "b", "x", "claude folder/postacie").CreatedFolders);
        Assert.Empty(editor.CreatePage(project, "c", "x", null).CreatedFolders);
        Assert.Equal("Claude Folder/Postacie/a/d", editor.CreatePage(project, "d", "x", "a").Document);

        Assert.Contains("already has", Assert.Throws<ScrivenerException>(() => editor.CreatePage(project, "A", "y", "Postacie")).Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("", "x", null)]
    [InlineData("a\nb", "x", null)]
    [InlineData("a\u0001", "x", null)]
    [InlineData("a", " \n", null)]
    [InlineData("a", "x\u0001", null)]
    [InlineData("a", "x", "Szkic/Rozdział 1 - Początek")]
    [InlineData("a", "x", TestProject.Scene1)]
    public void BadPage_IsRejectedWithoutChanges(string title, string content, string? parent)
    {
        var before = State();
        Assert.Throws<ScrivenerException>(() => editor.CreatePage(project, title, content, parent));
        Assert.Equal(before, State());
    }

    [Fact]
    public void Update_ReplacesContentAndStyles()
    {
        var id = editor.CreatePage(project, "a", "# Title ł", null).Id;
        Assert.Null(editor.UpdatePage(project, id, "# Title ł\n", overwrite: false).Entry);

        Assert.NotNull(editor.UpdatePage(project, id, "no styles ó", overwrite: false).Entry);
        Assert.Equal("no styles ó", Read(id));
        Assert.False(File.Exists(files.DataFile(id, "content.styles")));

        writer.UndoLast(project);
        Assert.Equal("# Title ł", Read(id));
        // An undone version must not pass for the server's last write.
        Assert.NotNull(editor.UpdatePage(project, id, "third", overwrite: false).Entry);
    }

    [Fact]
    public void Update_KeepsAuthorChangesUnlessTold()
    {
        var id = editor.CreatePage(project, "a", "server version", null).Id;
        var path = files.DataFile(id, "content.rtf");
        File.WriteAllText(path, File.ReadAllText(path).Replace("server version", "author version, different", StringComparison.Ordinal));

        Assert.Contains("overwrite", Assert.Throws<ScrivenerException>(() => editor.UpdatePage(project, id, "new", overwrite: false)).Message, StringComparison.Ordinal);
        Assert.Equal("author version, different", Read(id));

        Assert.NotNull(editor.UpdatePage(project, id, "new", overwrite: true).Entry);
        Assert.Equal("new", Read(id));

        File.WriteAllText(files.DataFile(id, "content.comments"), "<Comments><Comment ID=\"x\"><![CDATA[{\\rtf1 a}]]></Comment></Comments>", new UTF8Encoding(false));
        Assert.Contains("comments", Assert.Throws<ScrivenerException>(() => editor.UpdatePage(project, id, "z", overwrite: true)).Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(TestProject.Scene1, "in the manuscript")]
    [InlineData("Miejsce: Gród Żmijowy", "is not among")]
    [InlineData("Do usunięcia", "is not among")]
    public void Update_RefusesDocumentsNotCreatedByServer(string document, string reason)
    {
        var before = State();
        var message = Assert.Throws<ScrivenerException>(() => editor.UpdatePage(project, document, "x", overwrite: true)).Message;

        Assert.Contains(reason, message, StringComparison.Ordinal);
        Assert.Equal(before, State());
    }

    [Fact]
    public void PageMovedToDraft_IsNoLongerWritable()
    {
        var id = editor.CreatePage(project, "a", "x", null).Id;
        // The author moves the page to the draft and then asks for a change.
        var xml = System.Xml.Linq.XDocument.Load(files.ScrivxPath);
        var page = xml.Descendants("BinderItem").Single(i => (string?)i.Attribute("UUID") == id);
        page.Remove();
        xml.Descendants("BinderItem").First(i => (string?)i.Attribute("Type") == "DraftFolder").Element("Children")!.Add(page);
        xml.Save(files.ScrivxPath);

        Assert.Contains("in the manuscript", Assert.Throws<ScrivenerException>(
            () => editor.UpdatePage(project, id, "y", overwrite: true)).Message, StringComparison.Ordinal);
    }
}
