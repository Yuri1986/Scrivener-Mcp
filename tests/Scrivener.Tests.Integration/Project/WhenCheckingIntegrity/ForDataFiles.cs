using Scrivener.Core.Project.Models;
using Scrivener.Tests.Common.Project.Services;

namespace Scrivener.Tests.Integration.Project.WhenCheckingIntegrity;

public sealed class ForDataFiles : IntegrityCheckTestBase
{
    [Fact]
    public void MissingFile()
    {
        File.Delete(Fixture.DataFile(TestProject.Scene2, "notes.rtf"));

        AssertProblem(ProblemSeverity.Error, "Scena 2", "the file notes.rtf is missing");
    }

    [Theory]
    [InlineData("content.rtf", "")]
    [InlineData("notes.rtf", "{\\rtf1 truncated ż")]
    [InlineData("content.comments", "<Comments><Comment>")]
    [InlineData("synopsis.txt", null)]
    public void UnreadableFile(string name, string? content)
    {
        File.WriteAllBytes(Fixture.DataFile(TestProject.Scene1, name), content is null ? [0xC5, 0x20] : System.Text.Encoding.UTF8.GetBytes(content));

        var problems = Check();

        // The second entry is a checksum mismatch.
        Assert.Equal([ProblemSeverity.Error, ProblemSeverity.Warning], problems.Select(p => p.Severity));
        Assert.All(problems, p => Assert.Contains("Scena 1", p.Message, StringComparison.Ordinal));
    }

    [Fact]
    public void ChangedFile()
    {
        File.WriteAllText(Fixture.DataFile(TestProject.Scene1, "synopsis.txt"), "A change from outside Scrivener");

        AssertProblem(ProblemSeverity.Warning, "Scena 1", "synopsis.txt", "checksum");
    }

    [Fact]
    public void MissingDataDirectory()
    {
        Directory.Delete(Fixture.DataFile(Fixture.Open().Find("Rozdział 1 - Początek").Id, ""));

        AssertProblem(ProblemSeverity.Warning, "Rozdział 1", "has no data directory");
    }

    [Fact]
    public void OrphanedDataDirectory()
    {
        Directory.CreateDirectory(Fixture.DataFile(Orphan, ""));
        File.Copy(Fixture.DataFile(TestProject.Scene2, "content.rtf"), Fixture.DataFile(Orphan, "content.rtf"));

        AssertProblem(ProblemSeverity.Warning, Orphan, "content.rtf", "Łąka pachniała macierzanką.");
    }
}