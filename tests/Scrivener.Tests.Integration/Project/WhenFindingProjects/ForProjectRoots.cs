using TUnit.Assertions.Enums;
namespace Scrivener.Tests.Integration.Project.WhenFindingProjects;

public sealed class ForProjectRoots : ProjectAccessTestBase
{
    [Test]
    public async Task FindsTheProject() => await Assert.That(Access().FindProjects()).IsEquivalentTo([Fixture.DirectoryPath], CollectionOrdering.Matching);
}