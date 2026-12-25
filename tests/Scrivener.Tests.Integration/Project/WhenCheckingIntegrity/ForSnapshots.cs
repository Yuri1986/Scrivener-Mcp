using Scrivener.Tests.Common.Project.Services;

namespace Scrivener.Tests.Integration.Project.WhenCheckingIntegrity;

public sealed class ForSnapshots : IntegrityCheckTestBase
{
    [Fact]
    public void ReportsOrphanedUnindexedAndMissing()
    {
        var folder = Path.Combine(Fixture.DirectoryPath, "Snapshots", TestProject.Scene2 + ".snapshots");
        var orphan = Path.Combine(Fixture.DirectoryPath, "Snapshots", Orphan + ".snapshots");
        Directory.CreateDirectory(orphan);
        File.Move(Path.Combine(folder, "2026-12-22-12-09-34+0100.rtf"), Path.Combine(orphan, "2026-12-22-12-09-34+0100.rtf"));

        var problems = Check();

        Assert.Equal(3, problems.Count);
        Assert.Contains("content file is missing", problems[0].Message, StringComparison.Ordinal);
        Assert.Contains(problems, p => p.Message.Contains("Orphaned snapshots (1)", StringComparison.Ordinal));
        Assert.Contains(problems, p => p.Message.Contains("has no entry in index.xml", StringComparison.Ordinal));
    }
}