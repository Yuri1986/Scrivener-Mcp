using Scrivener.Tests.Common.Project.Services;

namespace Scrivener.Tests.Integration.Project.WhenReadingSnapshots;

public sealed class ForProjectFromScrivener : SnapshotTestBase
{
    [Fact]
    public void ListsThemFromOldest()
    {
        var project = Fixture.Open();

        Assert.Equal([TestProject.Scene1, TestProject.Scene2], project.SnapshotDocumentIds());
        Assert.Equal(
            [("2026-12-21-22-22-05+0100", "Wersja ąę 1"), ("2026-12-21-22-22-25+0100", "Bez tytułu (Do zrobienia)")],
            project.Snapshots(TestProject.Scene1).Select(s => (s.Stamp, s.Title)));
        Assert.Empty(project.Snapshots(TestProject.Scene3));
    }
}