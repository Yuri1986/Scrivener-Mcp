using System.Text;

using Scrivener.Core.Common.Exceptions;
using Scrivener.Core.Configuration.Models;
using Scrivener.Core.IO.Services;
using Scrivener.Core.Project.Models;
using Scrivener.Core.Project.Services;
using Scrivener.Core.Writing.Models;
using Scrivener.Core.Writing.Services;
using Scrivener.Tests.Infrastructure;

namespace Scrivener.Tests.Writing;

public sealed class PageTests : IDisposable
{
    private readonly TestProject _files = new();
    private readonly ProjectWriter _writer;
    private readonly ProjectEditor _editor;
    private readonly ScrivenerProject _project;

    public PageTests()
    {
        var options = new ServerOptions { ProjectRoots = [_files.Root], AllowWrites = true, BackupDirectory = Path.Combine(_files.Root, "backups") };
        _writer = new ProjectWriter(options, new WritePolicy(options, new ProjectAccess(options, new FakeProcessDetector(false))), new AtomicFileWriter(), TimeProvider.System);
        _editor = new ProjectEditor(_writer, options, TimeProvider.System);
        _project = _files.Open();
    }

    public void Dispose() => _files.Dispose();

    private string Read(string document) => _project.ReadContent(_project.Find(document)).ToMarkdown();

    private Dictionary<string, string> State() => Directory.EnumerateFileSystemEntries(_files.DirectoryPath, "*", SearchOption.AllDirectories)
        .ToDictionary(f => f, f => File.Exists(f) ? Convert.ToBase64String(File.ReadAllBytes(f)) : "directory");

    [Fact]
    public void Page_IsCreatedInInboxBeforeTrash_AndUndoRestoresEveryByte()
    {
        var before = State();
        var result = _editor.CreatePage(_project, "Postać: Żaneta & \"spółka\"", "# Żaneta\n\n> Źdźbło", "Postacie");

        Assert.Equal(["Claude Folder", "Postacie"], result.CreatedFolders);
        var page = _project.Find(result.Id);
        Assert.Equal("Claude Folder/Postacie/Postać: Żaneta & \"spółka\"", page.Path);
        Assert.Equal(["Szkic", "Badania", "Claude Folder", "Kosz"], _project.Roots.Select(r => r.Title));
        Assert.Equal("# Żaneta\n\n> Źdźbło", Read(result.Id));

        // content.styles has no checksum, and the font comes from the project.
        var checksums = File.ReadAllText(_files.DataFile("", "docs.checksum"));
        Assert.Contains($"{result.Id}/content.rtf=", checksums, StringComparison.Ordinal);
        Assert.DoesNotContain("content.styles", checksums, StringComparison.Ordinal);
        var header = File.ReadAllText(_files.DataFile(TestProject.Scene1, "content.rtf")).Split("\\pard")[0];
        Assert.StartsWith(header, File.ReadAllText(_files.DataFile(result.Id, "content.rtf")), StringComparison.Ordinal);

        _writer.UndoLast(_project);
        Assert.Equal(before, State());
    }

    [Fact]
    public void SecondPage_ReusesFolders()
    {
        _editor.CreatePage(_project, "a", "x", "Postacie");
        Assert.Empty(_editor.CreatePage(_project, "b", "x", "claude folder/postacie").CreatedFolders);
        Assert.Empty(_editor.CreatePage(_project, "c", "x", null).CreatedFolders);
        Assert.Equal("Claude Folder/Postacie/a/d", _editor.CreatePage(_project, "d", "x", "a").Document);

        Assert.Contains("already has", Assert.Throws<ScrivenerException>(() => _editor.CreatePage(_project, "A", "y", "Postacie")).Message, StringComparison.Ordinal);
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
        Assert.Throws<ScrivenerException>(() => _editor.CreatePage(_project, title, content, parent));
        Assert.Equal(before, State());
    }

    [Fact]
    public void Update_ReplacesContentAndStyles()
    {
        var id = _editor.CreatePage(_project, "a", "# Title ł", null).Id;
        Assert.Null(_editor.UpdatePage(_project, id, "# Title ł\n", AuthorChanges.Protect).Entry);

        Assert.NotNull(_editor.UpdatePage(_project, id, "no styles ó", AuthorChanges.Protect).Entry);
        Assert.Equal("no styles ó", Read(id));
        Assert.False(File.Exists(_files.DataFile(id, "content.styles")));

        _writer.UndoLast(_project);
        Assert.Equal("# Title ł", Read(id));
        // An undone version must not pass for the server's last write.
        Assert.NotNull(_editor.UpdatePage(_project, id, "third", AuthorChanges.Protect).Entry);
    }

    [Fact]
    public void Update_KeepsAuthorChangesUnlessTold()
    {
        var id = _editor.CreatePage(_project, "a", "server version", null).Id;
        var path = _files.DataFile(id, "content.rtf");
        File.WriteAllText(path, File.ReadAllText(path).Replace("server version", "author version, different", StringComparison.Ordinal));

        Assert.Contains("overwrite", Assert.Throws<ScrivenerException>(() => _editor.UpdatePage(_project, id, "new", AuthorChanges.Protect)).Message, StringComparison.Ordinal);
        Assert.Equal("author version, different", Read(id));

        Assert.NotNull(_editor.UpdatePage(_project, id, "new", AuthorChanges.Overwrite).Entry);
        Assert.Equal("new", Read(id));

        File.WriteAllText(_files.DataFile(id, "content.comments"), "<Comments><Comment ID=\"x\"><![CDATA[{\\rtf1 a}]]></Comment></Comments>", new UTF8Encoding(false));
        Assert.Contains("comments", Assert.Throws<ScrivenerException>(() => _editor.UpdatePage(_project, id, "z", AuthorChanges.Overwrite)).Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(TestProject.Scene1, "in the manuscript")]
    [InlineData("Miejsce: Gród Żmijowy", "is not among")]
    [InlineData("Do usunięcia", "is not among")]
    public void Update_RefusesDocumentsNotCreatedByServer(string document, string reason)
    {
        var before = State();
        var message = Assert.Throws<ScrivenerException>(() => _editor.UpdatePage(_project, document, "x", AuthorChanges.Overwrite)).Message;

        Assert.Contains(reason, message, StringComparison.Ordinal);
        Assert.Equal(before, State());
    }

    [Fact]
    public void PageMovedToDraft_IsNoLongerWritable()
    {
        var id = _editor.CreatePage(_project, "a", "x", null).Id;
        // The author moves the page to the draft and then asks for a change.
        var xml = System.Xml.Linq.XDocument.Load(_files.ScrivxPath);
        var page = xml.Descendants("BinderItem").Single(i => (string?)i.Attribute("UUID") == id);
        page.Remove();
        xml.Descendants("BinderItem").First(i => (string?)i.Attribute("Type") == "DraftFolder").Element("Children")!.Add(page);
        xml.Save(_files.ScrivxPath);

        Assert.Contains("in the manuscript", Assert.Throws<ScrivenerException>(
            () => _editor.UpdatePage(_project, id, "y", AuthorChanges.Overwrite)).Message, StringComparison.Ordinal);
    }
}