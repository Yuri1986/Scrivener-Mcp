namespace Scrivener.Tests.Integration.Project.WhenFindingProjects;

public sealed class ForProjectRoots : ProjectAccessTestBase
{
    [Fact]
    public void FindsTheProject() => Assert.Equal([Fixture.DirectoryPath], Access().FindProjects());
}