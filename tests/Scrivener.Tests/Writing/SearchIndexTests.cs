using System.Xml.Linq;
using Scrivener.Core.Configuration;
using Scrivener.Core.IO;
using Scrivener.Core.Project;
using Scrivener.Core.Writing;
using Scrivener.Tests.Infrastructure;

namespace Scrivener.Tests.Writing;

public sealed class SearchIndexTests : IDisposable
{
    private readonly TestProject files = new();
    private readonly ProjectWriter writer;
    private readonly ProjectEditor editor;
    private readonly ScrivenerProject project;

    public SearchIndexTests()
    {
        var options = new ServerOptions { ProjectRoots = [files.Root], AllowWrites = true, BackupDirectory = Path.Combine(files.Root, "backups") };
        writer = new ProjectWriter(options, new WritePolicy(options, new ProjectAccess(options, new FakeProcessDetector(false))), new AtomicFileWriter());
        editor = new ProjectEditor(writer, options, TimeProvider.System);
        project = files.Open();
    }

    private string IndexPath => Path.Combine(files.DirectoryPath, "Files", "search.indexes");

    public void Dispose() => files.Dispose();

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
        editor.SetSynopsis(project, TestProject.Scene2, "Line \"ż\" & <b>\nsecond");

        Assert.Equal(
            before.Replace(
                "<Synopsis>Nowa synopsa: Borys wraca nad Wisłokę. Źrebię ucieka.</Synopsis>",
                "<Synopsis>Line &quot;ż&quot; &amp; &lt;b&gt;\nsecond</Synopsis>", StringComparison.Ordinal),
            File.ReadAllText(IndexPath));

        editor.SetSynopsis(project, TestProject.Scene2, "");
        Assert.Null(Entry(TestProject.Scene2)!.Element("Synopsis"));
    }

    [Fact]
    public void NotesAndCustomMetadata_KeepScrivenerElementOrder()
    {
        editor.AppendNote(project, TestProject.Scene3A, "source ź", null);
        editor.SetCustomMetadata(project, TestProject.Scene3A, "Pora dnia", "świt");
        editor.SetCustomMetadata(project, TestProject.Scene3A, "Gotowe", "yes");
        editor.SetSynopsis(project, TestProject.Scene3A, "s");

        var entry = Entry(TestProject.Scene3A)!;
        Assert.Equal(["Title", "Synopsis", "Text", "CustomMetaData", "Notes"], entry.Elements().Select(e => e.Name.LocalName));
        Assert.Equal("Yes 1", entry.Element("CustomMetaData")!.Value);
        Assert.EndsWith("source ź", entry.Element("Notes")!.Value, StringComparison.Ordinal);
    }

    [Fact]
    public void Page_IsIndexedInOrder_AndRemovedByUndo()
    {
        var original = File.ReadAllBytes(IndexPath);
        var id = editor.CreatePage(project, "New ż", "content ść **of the page**", "Postacie").Id;

        Assert.Equal("New ż", Entry(id)!.Element("Title")!.Value);
        Assert.Equal("content ść of the page", Entry(id)!.Element("Text")!.Value);
        var ids = XDocument.Load(IndexPath).Descendants("Document").Select(d => (string)d.Attribute("ID")!).ToList();
        Assert.Equal(ids.Order(StringComparer.Ordinal), ids);
        Assert.Equal(15, ids.Count);

        writer.UndoLast(project);
        Assert.Equal(original, File.ReadAllBytes(IndexPath));
    }

    [Fact]
    public void Undo_WorksAfterScrivenerRewroteIndex_AndKeepsItsOtherChanges()
    {
        var old = project.ReadSynopsis(project.Find(TestProject.Scene2));
        editor.SetSynopsis(project, TestProject.Scene2, "new");
        File.WriteAllText(IndexPath, File.ReadAllText(IndexPath).Replace("Opis zmyślonego grodu.", "Change by Scrivener", StringComparison.Ordinal));

        writer.UndoLast(project);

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

        Assert.NotNull(editor.SetSynopsis(project, TestProject.Scene2, "new").Entry);
        Assert.Equal(content, File.Exists(IndexPath) ? File.ReadAllText(IndexPath) : null);
    }
}
