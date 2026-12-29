using Scrivener.Tests.Common.Project.Services;

using TUnit.Assertions.Enums;

namespace Scrivener.Tests.Integration.Project.WhenReadingSnapshots;

public sealed class ForProjectFromScrivener : ProjectTestBase
{
    [Test]
    public async Task ListsThemFromOldest()
    {
        var project = Fixture.Open();

        await Assert.That(project.Snapshots.DocumentIds()).IsEquivalentTo([TestProject.Scene1, TestProject.Scene2], CollectionOrdering.Matching);
        (string Stamp, string? Title)[] expected = [("2026-12-21-22-22-05+0100", "Wersja ąę 1"), ("2026-12-21-22-22-25+0100", "Bez tytułu (Do zrobienia)")];
        await Assert.That(project.Snapshots.Of(TestProject.Scene1).Select(s => (s.Stamp, s.Title))).IsEquivalentTo(expected, CollectionOrdering.Matching);
        await Assert.That(project.Snapshots.Of(TestProject.Scene3)).IsEmpty();
    }
}