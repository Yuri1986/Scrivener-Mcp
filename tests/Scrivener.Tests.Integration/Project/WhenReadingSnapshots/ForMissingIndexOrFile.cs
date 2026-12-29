using Scrivener.Core.Common.Exceptions;
using Scrivener.Tests.Common.Project.Services;

namespace Scrivener.Tests.Integration.Project.WhenReadingSnapshots;

public sealed class ForMissingIndexOrFile : ProjectTestBase
{
    [Test]
    public async Task IsStillListed()
    {
        File.Delete(Path.Combine(SnapshotFolder(TestProject.Scene2), "index.xml"));
        File.Delete(Path.Combine(SnapshotFolder(TestProject.Scene1), "2026-12-21-22-22-05+0100.rtf"));
        var project = Fixture.Open();

        var unindexed = project.Snapshots.Of(TestProject.Scene2).Single();
        await Assert.That(unindexed.Title).IsNull();
        await Assert.That(project.Snapshots.Read(unindexed).PlainText).StartsWith("Łąka pachniała");
        var missing = project.Snapshots.Of(TestProject.Scene1)[0];
        await Assert.That(missing.HasFile).IsFalse();
        await Assert.That(Assert.Throws<ScrivenerException>(() => project.Snapshots.Read(missing)).Message).Contains("content file is missing");
    }
}