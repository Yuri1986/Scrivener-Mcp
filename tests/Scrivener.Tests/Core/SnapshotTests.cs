using System.Xml.Linq;

using Scrivener.Core.Common.Exceptions;
using Scrivener.Tests.Infrastructure;

namespace Scrivener.Tests.Core;

public sealed class SnapshotTests : IDisposable
{
    private readonly TestProject _files = new();

    public void Dispose() => _files.Dispose();

    private string Folder(string id) => Path.Combine(_files.DirectoryPath, "Snapshots", id + ".snapshots");

    [Fact]
    public void Snapshots_AreListedFromOldest()
    {
        var project = _files.Open();

        Assert.Equal([TestProject.Scene1, TestProject.Scene2], project.SnapshotDocumentIds());
        Assert.Equal(
            [("2026-12-21-22-22-05+0100", "Wersja ąę 1"), ("2026-12-21-22-22-25+0100", "Bez tytułu (Do zrobienia)")],
            project.Snapshots(TestProject.Scene1).Select(s => (s.Stamp, s.Title)));
        Assert.Empty(project.Snapshots(TestProject.Scene3));
    }

    /// <summary>An independent source: the text that Scrivener itself saved in snapshot.indexes.</summary>
    [Fact]
    public void SnapshotContent_MatchesScrivenersOwnIndex()
    {
        var project = _files.Open();
        var compared = 0;
        foreach (var id in project.SnapshotDocumentIds())
        {
            var index = XDocument.Load(Path.Combine(Folder(id), "snapshot.indexes")).Descendants("Snapshot").ToList();
            foreach (var (snapshot, entry) in project.Snapshots(id).Zip(index))
            {
                var expected = string.Join('\n', ((string)entry.Element("Text")!).ReplaceLineEndings("\n").Split('\n').Select(l => l.TrimEnd())).TrimEnd();
                Assert.Equal(expected, project.ReadSnapshot(snapshot).PlainText);
                Assert.Equal(((string?)entry.Element("Comments") ?? "").Trim(), string.Join('\n', project.ReadSnapshotComments(snapshot).Values.Select(c => c.Text)));
                compared++;
            }
        }

        Assert.Equal(3, compared);
    }

    [Theory]
    [InlineData("021E7A6D-B6AC-4B12-926C-90E27256A828/2020-01-01-00-00-00+0100")]
    [InlineData("021E7A6D-B6AC-4B12-926C-90E27256A828")]
    [InlineData("021E7A6D-B6AC-4B12-926C-90E27256A828/../index")]
    [InlineData("../../Files/2026-12-21-22-22-05+0100")]
    [InlineData("")]
    public void FindSnapshot_RejectsUnknownId(string id) =>
        Assert.Contains("list_snapshots", Assert.Throws<ScrivenerException>(() => _files.Open().FindSnapshot(id)).Message, StringComparison.Ordinal);

    [Fact]
    public void Snapshot_WithoutIndexOrFile_IsStillListed()
    {
        File.Delete(Path.Combine(Folder(TestProject.Scene2), "index.xml"));
        File.Delete(Path.Combine(Folder(TestProject.Scene1), "2026-12-21-22-22-05+0100.rtf"));
        var project = _files.Open();

        var unindexed = Assert.Single(project.Snapshots(TestProject.Scene2));
        Assert.Null(unindexed.Title);
        Assert.StartsWith("Łąka pachniała", project.ReadSnapshot(unindexed).PlainText, StringComparison.Ordinal);
        var missing = project.Snapshots(TestProject.Scene1)[0];
        Assert.False(missing.HasFile);
        Assert.Contains("content file is missing", Assert.Throws<ScrivenerException>(() => project.ReadSnapshot(missing)).Message, StringComparison.Ordinal);
    }
}