using System.Xml.Linq;

using Scrivener.Core.Project.Models;
using Scrivener.Core.Project.Services;
using Scrivener.Tests.Infrastructure;

namespace Scrivener.Tests.Core;

public sealed class IntegrityCheckTests : IDisposable
{
    private const string Orphan = "0B6A8C1E-7F5B-4C67-9B0E-6B1C0D7F3A11";

    private readonly TestProject _files = new();

    public IntegrityCheckTests()
    {
        // Git does not store the empty directories that Scrivener creates for empty documents.
        foreach (var item in _files.Open().Items(includeTrash: true).Where(i => i.Parent is not null))
        {
            Directory.CreateDirectory(_files.DataFile(item.Id, ""));
        }
    }

    public void Dispose() => _files.Dispose();

    private IReadOnlyList<IntegrityProblem> Check() => IntegrityCheck.Run(_files.Open());

    private void AssertProblem(ProblemSeverity severity, params string[] fragments)
    {
        var problem = Assert.Single(Check());
        Assert.Equal(severity, problem.Severity);
        Assert.All(fragments, f => Assert.Contains(f, problem.Message, StringComparison.Ordinal));
    }

    private void EditBinder(Action<XDocument> edit)
    {
        var xml = XDocument.Load(_files.ScrivxPath);
        edit(xml);
        xml.Save(_files.ScrivxPath);
    }

    private static XElement Element(XDocument xml, string id) => xml.Descendants("BinderItem").Single(i => (string?)i.Attribute("UUID") == id);

    [Fact]
    public void ProjectFromScrivener_HasNoProblems() => Assert.Empty(Check());

    [Fact]
    public void DuplicateUuid()
    {
        // Scene 2 and 3a point to the same content; an orphaned directory is left of Scene 3a.
        EditBinder(xml => Element(xml, TestProject.Scene3A).SetAttributeValue("UUID", TestProject.Scene2));

        var problems = Check();

        Assert.Equal(2, problems.Count);
        Assert.Equal(ProblemSeverity.Error, problems[0].Severity);
        Assert.Contains("Scena 3a: Wspomnienie", problems[0].Message, StringComparison.Ordinal);
        Assert.Contains($"Orphaned directory Files/Data/{TestProject.Scene3A}", problems[1].Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(null, "has no UUID")]
    [InlineData("../../x", "invalid UUID")]
    public void MissingOrInvalidUuid(string? value, string expected)
    {
        EditBinder(xml => Element(xml, TestProject.Scene3A).SetAttributeValue("UUID", value));

        Assert.Contains(Check(), p => p.Severity == ProblemSeverity.Error && p.Message.Contains(expected, StringComparison.Ordinal));
    }

    [Fact]
    public void MissingDraftFolder()
    {
        EditBinder(xml => xml.Descendants("BinderItem").Single(i => (string?)i.Attribute("Type") == "DraftFolder").SetAttributeValue("Type", "Folder"));

        // An ordinary folder must have a data directory, so there is a second warning too.
        Assert.Contains(Check(), p => p.Severity == ProblemSeverity.Error && p.Message.Contains("DraftFolder", StringComparison.Ordinal));
    }

    [Fact]
    public void MissingFile()
    {
        File.Delete(_files.DataFile(TestProject.Scene2, "notes.rtf"));

        AssertProblem(ProblemSeverity.Error, "Scena 2", "the file notes.rtf is missing");
    }

    [Theory]
    [InlineData("content.rtf", "")]
    [InlineData("notes.rtf", "{\\rtf1 truncated ż")]
    [InlineData("content.comments", "<Comments><Comment>")]
    [InlineData("synopsis.txt", null)]
    public void UnreadableFile(string name, string? content)
    {
        File.WriteAllBytes(_files.DataFile(TestProject.Scene1, name), content is null ? [0xC5, 0x20] : System.Text.Encoding.UTF8.GetBytes(content));

        var problems = Check();

        // The second entry is a checksum mismatch.
        Assert.Equal([ProblemSeverity.Error, ProblemSeverity.Warning], problems.Select(p => p.Severity));
        Assert.All(problems, p => Assert.Contains("Scena 1", p.Message, StringComparison.Ordinal));
    }

    [Fact]
    public void ChangedFile()
    {
        File.WriteAllText(_files.DataFile(TestProject.Scene1, "synopsis.txt"), "A change from outside Scrivener");

        AssertProblem(ProblemSeverity.Warning, "Scena 1", "synopsis.txt", "checksum");
    }

    [Fact]
    public void MissingDataDirectory()
    {
        Directory.Delete(_files.DataFile(_files.Open().Find("Rozdział 1 - Początek").Id, ""));

        AssertProblem(ProblemSeverity.Warning, "Rozdział 1", "has no data directory");
    }

    [Fact]
    public void OrphanedDataDirectory()
    {
        Directory.CreateDirectory(_files.DataFile(Orphan, ""));
        File.Copy(_files.DataFile(TestProject.Scene2, "content.rtf"), _files.DataFile(Orphan, "content.rtf"));

        AssertProblem(ProblemSeverity.Warning, Orphan, "content.rtf", "Łąka pachniała macierzanką.");
    }

    [Fact]
    public void Snapshots_OrphanedUnindexedAndMissing()
    {
        var folder = Path.Combine(_files.DirectoryPath, "Snapshots", TestProject.Scene2 + ".snapshots");
        var orphan = Path.Combine(_files.DirectoryPath, "Snapshots", Orphan + ".snapshots");
        Directory.CreateDirectory(orphan);
        File.Move(Path.Combine(folder, "2026-12-22-12-09-34+0100.rtf"), Path.Combine(orphan, "2026-12-22-12-09-34+0100.rtf"));

        var problems = Check();

        Assert.Equal(3, problems.Count);
        Assert.Contains("content file is missing", problems[0].Message, StringComparison.Ordinal);
        Assert.Contains(problems, p => p.Message.Contains("Orphaned snapshots (1)", StringComparison.Ordinal));
        Assert.Contains(problems, p => p.Message.Contains("has no entry in index.xml", StringComparison.Ordinal));
    }

    [Fact]
    public void Check_ChangesNothing()
    {
        var before = State();
        Check();
        Assert.Equal(before, State());

        Dictionary<string, DateTime> State() => Directory.EnumerateFileSystemEntries(_files.DirectoryPath, "*", SearchOption.AllDirectories)
            .ToDictionary(f => f, File.GetLastWriteTimeUtc);
    }
}