using Scrivener.Core.Project.Models;
using Scrivener.Tests.Common.Project.Services;

using TUnit.Assertions.Enums;

namespace Scrivener.Tests.Integration.Project.WhenCheckingIntegrity;

public sealed class ForDataFiles : IntegrityCheckTestBase
{
    [Test]
    public async Task MissingFile()
    {
        File.Delete(Fixture.DataFile(TestProject.Scene2, "notes.rtf"));

        await AssertProblem(ProblemSeverity.Error, "Scena 2", "the file notes.rtf is missing");
    }

    [Test]
    [Arguments("content.rtf", "")]
    [Arguments("notes.rtf", "{\\rtf1 truncated ż")]
    [Arguments("content.comments", "<Comments><Comment>")]
    [Arguments("synopsis.txt", null)]
    public async Task UnreadableFile(string name, string? content)
    {
        File.WriteAllBytes(Fixture.DataFile(TestProject.Scene1, name), content is null ? [0xC5, 0x20] : System.Text.Encoding.UTF8.GetBytes(content));

        var problems = Check();

        // The second entry is a checksum mismatch.
        await Assert.That(problems.Select(p => p.Severity)).IsEquivalentTo([ProblemSeverity.Error, ProblemSeverity.Warning], CollectionOrdering.Matching);
        foreach (var p in problems)
        {
            await Assert.That(p.Message).Contains("Scena 1");
        }
    }

    [Test]
    public async Task ChangedFile()
    {
        File.WriteAllText(Fixture.DataFile(TestProject.Scene1, "synopsis.txt"), "A change from outside Scrivener");

        await AssertProblem(ProblemSeverity.Warning, "Scena 1", "synopsis.txt", "checksum");
    }

    [Test]
    public async Task MissingDataDirectory()
    {
        Directory.Delete(Fixture.DataFile(Fixture.Open().Find("Rozdział 1 - Początek").Id, ""));

        await AssertProblem(ProblemSeverity.Warning, "Rozdział 1", "has no data directory");
    }

    [Test]
    public async Task OrphanedDataDirectory()
    {
        Directory.CreateDirectory(Fixture.DataFile(Orphan, ""));
        File.Copy(Fixture.DataFile(TestProject.Scene2, "content.rtf"), Fixture.DataFile(Orphan, "content.rtf"));

        await AssertProblem(ProblemSeverity.Warning, Orphan, "content.rtf", "Łąka pachniała macierzanką.");
    }
}