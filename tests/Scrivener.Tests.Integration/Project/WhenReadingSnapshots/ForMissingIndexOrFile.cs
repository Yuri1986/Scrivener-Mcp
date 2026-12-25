using Scrivener.Core.Common.Exceptions;
using Scrivener.Tests.Common.Project.Services;

namespace Scrivener.Tests.Integration.Project.WhenReadingSnapshots;

public sealed class ForMissingIndexOrFile : ProjectTestBase
{
    [Fact]
    public void IsStillListed()
    {
        File.Delete(Path.Combine(SnapshotFolder(TestProject.Scene2), "index.xml"));
        File.Delete(Path.Combine(SnapshotFolder(TestProject.Scene1), "2026-12-21-22-22-05+0100.rtf"));
        var project = Fixture.Open();

        var unindexed = Assert.Single(project.Snapshots(TestProject.Scene2));
        Assert.Null(unindexed.Title);
        Assert.StartsWith("Łąka pachniała", project.ReadSnapshot(unindexed).PlainText, StringComparison.Ordinal);
        var missing = project.Snapshots(TestProject.Scene1)[0];
        Assert.False(missing.HasFile);
        Assert.Contains("content file is missing", Assert.Throws<ScrivenerException>(() => project.ReadSnapshot(missing)).Message, StringComparison.Ordinal);
    }
}