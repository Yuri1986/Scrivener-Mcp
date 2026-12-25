using System.Xml.Linq;

using Scrivener.Core.Configuration.Models;
using Scrivener.Core.IO.Services;
using Scrivener.Core.Project.Models;
using Scrivener.Core.Project.Services;
using Scrivener.Core.Writing.Services;
using Scrivener.Tests.Infrastructure;

namespace Scrivener.Tests.Writing;

public sealed class SearchIndexTests : IDisposable
{
    private readonly TestProject _files = new();
    private readonly ProjectWriter _writer;
    private readonly ProjectEditor _editor;
    private readonly ScrivenerProject _project;

    public SearchIndexTests()
    {
        var options = new ServerOptions { ProjectRoots = [_files.Root], AllowWrites = true, BackupDirectory = Path.Combine(_files.Root, "backups") };
        _writer = new ProjectWriter(options, new WritePolicy(options, new ProjectAccess(options, new FakeProcessDetector(false))), new AtomicFileWriter(), TimeProvider.System);
        _editor = new ProjectEditor(_writer, options, TimeProvider.System);
        _project = _files.Open();
    }

    private string IndexPath => Path.Combine(_files.DirectoryPath, "Files", "search.indexes");

    public void Dispose() => _files.Dispose();

    private XElement? Entry(string id) => XDocument.Load(IndexPath).Descendants("Document").SingleOrDefault(d => (string?)d.Attribute("ID") == id);

    [Fact]
    public void ScrivenerFile_SurvivesReadAndWriteByteForByte()
    {
        var original = File.ReadAllBytes(IndexPath);
        Assert.Equal(original, ScrivenerXml.ToBytes(ScrivenerXml.Load(original)));
    }

    [Fact]
    public void Synopsis_ChangesOnlyItsOwnLines()
    {
        var before = File.ReadAllText(IndexPath);
        _editor.SetSynopsis(_project, TestProject.Scene2, "Line \"ż\" & <b>\nsecond");

        Assert.Equal(
            before.Replace(
                "<Synopsis>Nowa synopsa: Borys wraca nad Wisłokę. Źrebię ucieka.</Synopsis>",
                "<Synopsis>Line &quot;ż&quot; &amp; &lt;b&gt;\nsecond</Synopsis>", StringComparison.Ordinal),
            File.ReadAllText(IndexPath));

        _editor.SetSynopsis(_project, TestProject.Scene2, "");
        Assert.Null(Entry(TestProject.Scene2)!.Element("Synopsis"));
    }

    [Fact]
    public void NotesAndCustomMetadata_KeepScrivenerElementOrder()
    {
        _editor.AppendNote(_project, TestProject.Scene3A, "source ź", null);
        _editor.SetCustomMetadata(_project, TestProject.Scene3A, "Pora dnia", "świt");
        _editor.SetCustomMetadata(_project, TestProject.Scene3A, "Gotowe", "yes");
        _editor.SetSynopsis(_project, TestProject.Scene3A, "s");

        var entry = Entry(TestProject.Scene3A)!;
        Assert.Equal(["Title", "Synopsis", "Text", "CustomMetaData", "Notes"], entry.Elements().Select(e => e.Name.LocalName));
        Assert.Equal("Yes 1", entry.Element("CustomMetaData")!.Value);
        Assert.EndsWith("source ź", entry.Element("Notes")!.Value, StringComparison.Ordinal);
    }

    [Fact]
    public void Page_IsIndexedInOrder_AndRemovedByUndo()
    {
        var original = File.ReadAllBytes(IndexPath);
        var id = _editor.CreatePage(_project, "New ż", "content ść **of the page**", "Postacie").Id;

        Assert.Equal("New ż", Entry(id)!.Element("Title")!.Value);
        Assert.Equal("content ść of the page", Entry(id)!.Element("Text")!.Value);
        var ids = XDocument.Load(IndexPath).Descendants("Document").Select(d => (string)d.Attribute("ID")!).ToList();
        Assert.Equal(ids.Order(StringComparer.Ordinal), ids);
        Assert.Equal(15, ids.Count);

        _writer.UndoLast(_project);
        Assert.Equal(original, File.ReadAllBytes(IndexPath));
    }

    [Fact]
    public void Undo_WorksAfterScrivenerRewroteIndex_AndKeepsItsOtherChanges()
    {
        var old = _project.ReadSynopsis(_project.Find(TestProject.Scene2));
        _editor.SetSynopsis(_project, TestProject.Scene2, "new");
        File.WriteAllText(IndexPath, File.ReadAllText(IndexPath).Replace("Opis zmyślonego grodu.", "Change by Scrivener", StringComparison.Ordinal));

        _writer.UndoLast(_project);

        Assert.Equal(old, Entry(TestProject.Scene2)!.Element("Synopsis")!.Value);
        Assert.Contains("Change by Scrivener", File.ReadAllText(IndexPath), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("<truncated ę")]
    [InlineData("<Other/>")]
    public void MissingOrBrokenIndex_DoesNotBlockWrite(string? content)
    {
        File.Delete(IndexPath);
        if (content is not null)
        {
            File.WriteAllText(IndexPath, content);
        }

        Assert.NotNull(_editor.SetSynopsis(_project, TestProject.Scene2, "new").Entry);
        Assert.Equal(content, File.Exists(IndexPath) ? File.ReadAllText(IndexPath) : null);
    }
}